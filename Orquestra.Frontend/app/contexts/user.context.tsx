
import { CONSTS_AUTH, iMe, iMeSimple } from '@/app/api/consts/auth';
import { Fetch } from '@/app/api/fetch';
import { USER_ROLE_ENUM } from '@/app/enums/userRoleEnum';
import { markSessionExpiryNotice } from '@/app/functions/session.expiry.notice';
import { createContext, Dispatch, ReactNode, SetStateAction, useEffect, useState } from 'react';

export interface iAuthUser {
    userId: string;
    fullName: string;
    role: USER_ROLE_ENUM;
    refreshTokenExpirationDate: string;
}

type UserContextType = {
    auth: iAuthUser | null;
    setAuth: Dispatch<SetStateAction<iAuthUser | null>>;
};

export const UserContext = createContext<UserContextType | undefined>(undefined);

export function UserProvider({ children }: { children: ReactNode }) {

    const [auth, setAuth] = useState<iAuthUser | null>(null);

    useEffect(() => {
        let isMounted = true;

        async function loadSession() {
            const session = await Fetch.get({ url: CONSTS_AUTH.meSimple, suppressUnauthorizedDialog: true }) as iMeSimple | undefined;

            if (!isMounted || !session?.isAuth || !session.roles?.length) {
                return;
            }

            const me = await Fetch.get({ url: `${CONSTS_AUTH.me}?checkExpirationDate=true`, suppressUnauthorizedDialog: true }) as iMe | undefined;

            if (!isMounted) {
                return;
            }

            if (!me?.isAuth || !me.roles?.length) {
                setAuth(null);
                return;
            }

            markSessionExpiryNotice();
            setAuth({
                userId: me.userId,
                fullName: me.userName,
                role: me.roles[0],
                refreshTokenExpirationDate: String(me.refreshTokenExpirationDate)
            });
        }

        void loadSession();

        return () => {
            isMounted = false;
        };
    }, []);

    return (
        <UserContext.Provider value={{ auth, setAuth }}>
            {children}
        </UserContext.Provider>
    );
}