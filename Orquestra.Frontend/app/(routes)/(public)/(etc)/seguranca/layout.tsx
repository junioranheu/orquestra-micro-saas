import SYSTEM from '@/app/consts/system';
import type { Metadata } from 'next';
import type { ReactNode } from 'react';

export const metadata: Metadata = {
    metadataBase: new URL(SYSTEM.URL_BASE!),
    title: `Segurança — ${SYSTEM.NAME}`,
    description: `Conheça os cuidados do ${SYSTEM.NAME} para proteger dados, acessos e informações de clientes e profissionais.`,
    alternates: {
        canonical: '/seguranca'
    },
    robots: {
        index: true,
        follow: true
    }
};

export default function SegurancaLayout({ children }: Readonly<{ children: ReactNode }>) {
    return children;
}