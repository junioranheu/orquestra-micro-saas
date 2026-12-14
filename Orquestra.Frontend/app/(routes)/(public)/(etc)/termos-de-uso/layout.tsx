import SYSTEM from '@/app/consts/system';
import type { Metadata } from 'next';
import type { ReactNode } from 'react';

export const metadata: Metadata = {
    metadataBase: new URL(SYSTEM.URL_BASE!),
    title: `Termos de uso — ${SYSTEM.NAME}`,
    description: `Consulte os termos de uso da plataforma ${SYSTEM.NAME}.`,
    alternates: {
        canonical: '/termos-de-uso'
    },
    robots: {
        index: true,
        follow: true
    }
};

export default function TermosDeUsoLayout({ children }: Readonly<{ children: ReactNode }>) {
    return children;
}