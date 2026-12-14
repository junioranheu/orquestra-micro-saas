import SYSTEM from '@/app/consts/system';
import type { Metadata } from 'next';
import type { ReactNode } from 'react';

export const metadata: Metadata = {
    metadataBase: new URL(SYSTEM.URL_BASE!),
    title: `Privacidade — ${SYSTEM.NAME}`,
    description: `Entenda como o ${SYSTEM.NAME} trata dados pessoais e atende aos direitos previstos na LGPD.`,
    alternates: {
        canonical: '/privacidade'
    },
    robots: {
        index: true,
        follow: true
    }
};

export default function PrivacidadeLayout({ children }: Readonly<{ children: ReactNode }>) {
    return children;
}