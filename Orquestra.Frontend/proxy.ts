import { NextResponse, type NextRequest } from 'next/server';
import { CONSTS_AUTH } from './app/api/consts/auth';
import { BASE } from './app/api/fetch';
import ROUTES from './app/consts/routes';
import SYSTEM from './app/consts/system';
import { MODULE_ENUM } from './app/enums/modulesEnum';

const BACKEND_URL = process.env.NEXT_PUBLIC_API_URL_BASE || '';

const PUBLIC_PATHS = [
    ROUTES.LANDING_PAGE, ROUTES.ETC_AJUDA, ROUTES.ETC_SEGURANCA,
    ROUTES.EMPRESA_VERIFICADA, ROUTES.USUARIO_VERIFICADO, ROUTES.ERRO_503
];

const PUBLIC_PATHS_BLOCKED_WITH_TOKEN = [
    ROUTES.LOGIN, ROUTES.CRIAR_CONTA, ROUTES.USUARIO_SENHA_REDEFINIDA
];

export const MODULES_PERMISSIONS: Record<string, string[]> = {
    // [ROUTES.EMPRESA_CLIENTES]: ['*'],
    // [ROUTES.EMPRESA_COLABORADORES]: ['*'],
    [ROUTES.EMPRESA_COLABORADORES]: [MODULE_ENUM.Member.toString()],
    [ROUTES.EMPRESA_CLIENTES]: [MODULE_ENUM.Client.toString()],
    [ROUTES.EMPRESA_AGENDAMENTOS]: [MODULE_ENUM.Scheduling.toString()],
    [ROUTES.EMPRESA_INTEGRACAO_WHATSAPP]: [MODULE_ENUM.IntegrationWhatsApp.toString()],
    [ROUTES.EMPRESA_ACOMPANHAMENTOS]: [MODULE_ENUM.CostumerFollowUp.toString()],
    [ROUTES.EMPRESA_NOTA_FISCAL]: [MODULE_ENUM.Invoice.toString()],
    [ROUTES.EMPRESA_FINANCEIRO]: [MODULE_ENUM.Sales.toString()],
    [ROUTES.EMPRESA_ORCAMENTO]: [MODULE_ENUM.Quote.toString()],
    [ROUTES.EMPRESA_ORDEM_DE_SERVICO]: [MODULE_ENUM.ServiceOrder.toString()],
    [ROUTES.EMPRESA_ESTOQUE]: [MODULE_ENUM.Inventory.toString()]
};

export async function proxy(request: NextRequest) {
    const token = request.cookies.get(SYSTEM.COOKIE_AUTH_BACK)?.value;
    const pathname = request.nextUrl.pathname;

    const isPublicPath = PUBLIC_PATHS.some(x => pathname.startsWith(x));

    // #1 - Rota pública;
    if (isPublicPath) {
        return NextResponse.next();
    }

    const isPublicPathBlockedWithToken = PUBLIC_PATHS_BLOCKED_WITH_TOKEN.some(x => pathname.startsWith(x));

    // #2 - Rotas públicas que são bloqueadas caso o usuário não tenha um token;
    if (!token) {
        if (isPublicPathBlockedWithToken) {
            return NextResponse.next();
        }

        const loginUrl = new URL(ROUTES.LOGIN, request.url);
        loginUrl.searchParams.set(SYSTEM.SESSION_EXPIRED_QUERY, 'true');

        return NextResponse.redirect(loginUrl);
    }

    // #3 - Com token: redireciona home ('/') e rotas públicas para dashboard;
    if (pathname === '/' || isPublicPathBlockedWithToken) {
        return NextResponse.redirect(new URL(ROUTES.DASHBOARD, request.url));
    }

    // #4 - Checar se o usuário tem acesso à rota;
    const access = await handleCheckUserAccess(pathname, request);

    if (access.result === 'unauthenticated') {
        const loginUrl = new URL(ROUTES.LOGIN, request.url);
        loginUrl.searchParams.set(SYSTEM.SESSION_EXPIRED_QUERY, 'true');

        return withAuthCookieUpdate(NextResponse.redirect(loginUrl), access.authCookieUpdate);
    }

    if (access.result === 'unavailable') {
        return withAuthCookieUpdate(NextResponse.redirect(new URL(ROUTES.ERRO_503, request.url)), access.authCookieUpdate);
    }

    if (access.result === 'denied') {
        return withAuthCookieUpdate(NextResponse.redirect(new URL(ROUTES.ERRO_403, request.url)), access.authCookieUpdate);
    }

    return withAuthCookieUpdate(NextResponse.next(), access.authCookieUpdate);
}

export const config = {
    matcher: ['/((?!api|_next/static|_next/image|favicon.ico).*)'],
};

type AuthCookieUpdate = { value: string; expires?: Date; maxAge?: number };

type RouteAccess = {
    result: 'allowed' | 'denied' | 'unauthenticated' | 'unavailable';
    authCookieUpdate?: AuthCookieUpdate;
};

async function handleCheckUserAccess(pathname: string, request: NextRequest): Promise<RouteAccess> {
    try {
        const matchingRoute = Object.keys(MODULES_PERMISSIONS).find(route =>
            pathname === route || pathname.startsWith(`${route}/`)
        );
        const mustModulePermissions = matchingRoute ? MODULES_PERMISSIONS[matchingRoute] : undefined;

        if (!mustModulePermissions) {
            return { result: 'allowed' };
        }

        const authBackCookie = request.cookies.get(SYSTEM.COOKIE_AUTH_BACK)?.value;

        if (!authBackCookie) {
            return { result: 'unauthenticated' };
        }

        const headers: Record<string, string> = {
            'Accept': 'application/json',
            'Cookie': `${SYSTEM.COOKIE_AUTH_BACK}=${authBackCookie}`
        };

        const urlMeModulesNormalized = `${BACKEND_URL}${CONSTS_AUTH.meModules.replace(BASE, '')}`;

        const res = await fetch(urlMeModulesNormalized, {
            method: 'GET',
            headers,
            cache: 'no-store',
            signal: AbortSignal.timeout(5000)
        });

        const authCookieUpdate = getAuthCookieUpdate(res);

        if (!res.ok) {
            if (res.status === 401 || res.status === 419) {
                return { result: 'unauthenticated', authCookieUpdate };
            }

            return { result: res.status >= 500 ? 'unavailable' : 'denied', authCookieUpdate };
        }

        const userModules: unknown = await res.json();

        if (!Array.isArray(userModules) || !userModules.every(module => typeof module === 'number')) {
            return { result: 'unavailable', authCookieUpdate };
        }

        const specificModules = mustModulePermissions.filter(role => role !== '*');
        const hasAccess = specificModules.length === 0 ? true : specificModules.some(role => userModules.includes(Number(role)));

        return { result: hasAccess ? 'allowed' : 'denied', authCookieUpdate };
    } catch {
        return { result: 'unavailable' };
    }
}

function getAuthCookieUpdate(response: Response): AuthCookieUpdate | undefined {
    const setCookies = response.headers.getSetCookie?.() ?? [];
    const cookieHeader = setCookies.find(cookie => cookie.startsWith(`${SYSTEM.COOKIE_AUTH_BACK}=`));

    if (!cookieHeader) {
        return undefined;
    }

    const value = cookieHeader.slice(`${SYSTEM.COOKIE_AUTH_BACK}=`.length).split(';', 1)[0];
    if (/max-age=0|expires=thu, 01 jan 1970/i.test(cookieHeader)) {
        return { value: '', maxAge: 0 };
    }

    const expiresAttribute = cookieHeader.match(/(?:^|;)\s*expires=([^;]+)/i)?.[1];
    const expires = expiresAttribute ? new Date(expiresAttribute) : undefined;

    return {
        value,
        ...(expires && !Number.isNaN(expires.getTime()) ? { expires } : {})
    };
}

function withAuthCookieUpdate(response: NextResponse, cookieUpdate?: AuthCookieUpdate) {
    if (cookieUpdate) {
        const { value, ...expirationOptions } = cookieUpdate;

        response.cookies.set(SYSTEM.COOKIE_AUTH_BACK, value, {
            httpOnly: true,
            secure: true,
            sameSite: 'lax',
            path: '/',
            ...expirationOptions
        });
    }

    return response;
}