'use client';
import LayoutTemplateMessage from '@/app/components/template/template-message';
import useTitle from '@/app/hooks/useTitle';

export default function Erro503() {

    useTitle('Serviço temporariamente indisponível');

    return (
        <LayoutTemplateMessage
            variant='warning'
            code='#503'
            title='Serviço temporariamente indisponível'
            description='Não foi possível validar seu acesso neste momento. Tente novamente em alguns instantes.'
            showHelpPage={true}
        />
    );
}