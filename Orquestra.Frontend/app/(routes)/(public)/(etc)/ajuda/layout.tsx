import SYSTEM from '@/app/consts/system';
import type { Metadata } from 'next';
import type { ReactNode } from 'react';

export const metadata: Metadata = {
    metadataBase: new URL(SYSTEM.URL_BASE!),
    title: `Central de ajuda — ${SYSTEM.NAME}`,
    description: `Tire dúvidas sobre agenda, clientes, financeiro, colaboradores, planos, privacidade e segurança no ${SYSTEM.NAME}.`,
    alternates: {
        canonical: '/ajuda'
    },
    openGraph: {
        type: 'website',
        locale: 'pt_BR',
        siteName: SYSTEM.NAME,
        title: `Central de ajuda — ${SYSTEM.NAME}`,
        description: `Encontre respostas sobre agendamentos, gestão de clientes, equipe, planos e privacidade.`,
        images: ['/og-image.png']
    }
};

export default function AjudaLayout({ children }: Readonly<{ children: ReactNode }>) {
    return children;
}