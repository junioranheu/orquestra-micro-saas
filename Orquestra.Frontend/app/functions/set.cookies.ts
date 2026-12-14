'use client';
import { CONSTS_AUTH } from '@/app/api/consts/auth';
import { CONSTS_USER, iUser, iUserInput } from '@/app/api/consts/user';
import { Fetch } from '@/app/api/fetch';
import ROUTES from '@/app/consts/routes';
import { iAuthUser } from '@/app/contexts/user.context';
import { clearSessionExpiryNotice, markSessionExpiryNotice } from '@/app/functions/session.expiry.notice';
import { AppRouterInstance } from 'next/dist/shared/lib/app-router-context.shared-runtime';
import { Dispatch, SetStateAction } from 'react';

interface iSetProps {
    type: 'auth' | 'create';
    user: iUserInput;
    setAuth: (value: iAuthUser | null) => void;
    router: AppRouterInstance;
    setIsRequestLoading?: Dispatch<SetStateAction<boolean>>;
}

export async function handleSetCookieAndLogin({ type, user, setAuth, router, setIsRequestLoading }: iSetProps) {
    const url = type === 'create' ? CONSTS_USER.create : CONSTS_AUTH.auth;
    const result = await Fetch.post({ url: url, body: user, setIsRequestLoading: setIsRequestLoading }) as iUser;
    // console.log(type, result);

    if (!result) {
        throw new Error();
    }

    if (type === 'create') {
        return;
    }

    markSessionExpiryNotice();

    setAuth({
        userId: result.userId,
        fullName: result.fullName,
        role: result.role,
        refreshTokenExpirationDate: result.refreshTokenExpirationDate
    });

    router.push(ROUTES.DASHBOARD);
}

interface iRemoveProps {
    setAuth: (value: iAuthUser | null) => void;
    router: AppRouterInstance;
}

export async function handleRemoveCookieAndLogout({ setAuth, router }: iRemoveProps) {
    try {
        clearSessionExpiryNotice();
        await Fetch.delete({ url: CONSTS_AUTH.logout });
    } finally {
        setAuth(null);
        router.push(ROUTES.LOGIN);
    }
}