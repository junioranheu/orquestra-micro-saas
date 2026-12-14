import swal from '@/app/functions/swal';
import swalUnauthorized from '@/app/functions/swal.unauthorized';
import toast from '@/app/functions/toast';
import NProgress from 'nprogress';
import { Dispatch, SetStateAction } from 'react';

interface iFetchProps {
    url: string;
    body?: unknown;
    blobExportName?: string;
    isFormData?: boolean;
    setIsRequestLoading?: Dispatch<SetStateAction<boolean>>;
    suppressUnauthorizedDialog?: boolean;
}

const HTTP = {
    GET: 'GET',
    POST: 'POST',
    PUT: 'PUT',
    DELETE: 'DELETE'
};

// Requests vão pelo proxy BFF same-origin (resolve Safari/ITP e CSRF);
export const BASE = '/api/bff';

export const Fetch = {
    async get({ url, blobExportName = '', isFormData = false, setIsRequestLoading, suppressUnauthorizedDialog }: iFetchProps) {
        return this.handleRequestAPI({ url, method: HTTP.GET, body: null, blobExportName, isFormData: isFormData, setIsRequestLoading, suppressUnauthorizedDialog });
    },

    async post({ url, body = null, isFormData = false, setIsRequestLoading }: iFetchProps) {
        return this.handleRequestAPI({ url, method: HTTP.POST, body, blobExportName: '', isFormData: isFormData, setIsRequestLoading });
    },

    async put({ url, body = null, isFormData = false, setIsRequestLoading }: iFetchProps) {
        return this.handleRequestAPI({ url, method: HTTP.PUT, body, blobExportName: '', isFormData: isFormData, setIsRequestLoading });
    },

    async delete({ url, body = null, isFormData = false, setIsRequestLoading }: iFetchProps) {
        return this.handleRequestAPI({ url, method: HTTP.DELETE, body, blobExportName: '', isFormData: isFormData, setIsRequestLoading });
    },

    async postIFormFile({ url, body, setIsRequestLoading }: iFetchProps & { body: FormData }) {
        return this.handleRequestAPI({ url, method: HTTP.POST, body, blobExportName: '', isFormData: true, setIsRequestLoading });
    },

    async handleRequestAPI<T = unknown>({
        url,
        method,
        body = null,
        blobExportName = '',
        isFormData = false,
        setIsRequestLoading,
        suppressUnauthorizedDialog = false
    }: iFetchProps & { method: typeof HTTP[keyof typeof HTTP] }): Promise<T | Blob | undefined> {
        if (!url) {
            return;
        }

        const headers: Record<string, string> = { 'Accept': 'application/json' };

        if (!isFormData) {
            headers['Content-Type'] = 'application/json';
        }

        let requestBody: BodyInit | undefined;

        if (isFormData) {
            if (!(body instanceof FormData)) {
                throw new TypeError('O corpo da requisição deve ser FormData.');
            }
            requestBody = body;
        } else if (body !== null) {
            requestBody = JSON.stringify(body);
        }

        try {
            if (setIsRequestLoading) {
                NProgress.start();
                setIsRequestLoading(true);
            }

            const response = await fetch(url, {
                method,
                headers,
                body: requestBody,
                credentials: 'include' // Cookies HttpOnly;
            });

            // Blob download;
            if (blobExportName) {
                if (!response.ok) {
                    swal({ content: await getErrorMessage(response), icon: 'error' });
                    return;
                }

                const blob = await response.blob();
                if (!blob.size) {
                    swal({ content: 'Não foi possível gerar o arquivo.', icon: 'error' });
                    return;
                }

                const urlObj = window.URL.createObjectURL(blob);
                const a = document.createElement('a');
                a.href = urlObj;
                a.download = blobExportName;
                document.body.appendChild(a);
                a.click();
                a.remove();

                return blob;
            }

            // console.log('response.status', response.status);

            // Forbidden;
            if (response.status === 403) {
                swal({ content: 'Você não tem permissão para acessar este recurso.', icon: 'error' });
                return;
            }

            // Too many requests (429);
            if (response.status === 429) {
                swal({ content: 'O sistema recebeu muitas solicitações em um curto período de tempo. Aguarde alguns instantes antes de tentar novamente.', icon: 'error' });
                return;
            }

            // Sessão expirada (419) ou Unauthorized (401);
            if (response.status === 419 || response.status === 401) {
                if (!suppressUnauthorizedDialog) {
                    swalUnauthorized(await getErrorMessage(response));
                }
                return;
            }

            // No Content (204);
            if (response.status === 204) {
                return;
            }

            if (!response.ok) {
                const message = await getErrorMessage(response);
                toast({ content: message, ms: 7500 });
                return;
            }

            return await response.json() as T;
        } catch (error: unknown) {
            if (error instanceof DOMException && error.name === 'AbortError') {
                return undefined;
            }

            const isApiOffline = error instanceof TypeError;

            if (isApiOffline) {
                swal({
                    content: 'Não foi possível conectar ao servidor. Aparentemente a API está indisponível. Tente novamente mais tarde.',
                    confirmFunction: () => location.reload(),
                    allowOutsideClick: false,
                    icon: 'error'
                });

                return;
            }

            console.error('API request failed');
            swal({ content: 'Não foi possível concluir a solicitação. Tente novamente.', icon: 'error' });
            throw error;
        } finally {
            if (setIsRequestLoading) {
                NProgress.done();
                setIsRequestLoading(false);
            }
        }
    }
};

async function getErrorMessage(response: Response): Promise<string> {
    const requestId = response.headers.get('X-Request-Id');
    if (response.status >= 500 && requestId) {
        return `Erro interno. Informe este código ao suporte: ${requestId}`;
    }

    let responseData: unknown;
    try {
        responseData = await response.json();
    } catch {
        responseData = undefined;
    }

    if (typeof responseData === 'string') {
        return responseData;
    }

    if (responseData && typeof responseData === 'object') {
        const data = responseData as { Messages?: unknown; messages?: unknown; message?: unknown; title?: unknown; errors?: unknown };
        const messages = Array.isArray(data.Messages) ? data.Messages : data.messages;
        if (Array.isArray(messages) && typeof messages[0] === 'string') {
            return messages[0];
        }
        if (typeof data.message === 'string') {
            return data.message;
        }
        if (typeof data.title === 'string') {
            return data.title;
        }
        if (data.errors && typeof data.errors === 'object') {
            const validationErrors = Object.values(data.errors).flat();
            const firstError = validationErrors.find((error): error is string => typeof error === 'string');
            if (firstError) {
                return firstError;
            }
        }
    }

    return response.statusText || 'Não foi possível concluir a solicitação.';
}

export function handleCheckApiError(result: unknown): [boolean, string] {
    if (!result || typeof result !== 'object') {
        return [false, ''];
    }

    const value = result as { error?: unknown; status?: unknown; code?: unknown; messages?: unknown };
    const hasError = Boolean(value.error) || (value.status !== undefined && value.status !== 200) || (value.code !== undefined && value.code !== 200);
    const messages = Array.isArray(value.messages) ? value.messages : [];
    const msg = (typeof messages[0] === 'string' ? messages[0] : '') || (typeof value.error === 'string' ? value.error : '');

    return [hasError, msg];
}