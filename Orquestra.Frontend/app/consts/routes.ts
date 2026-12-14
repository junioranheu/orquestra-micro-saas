import SYSTEM from './system';

const ROUTES = {
    LANDING_PAGE: `/${SYSTEM.NAME.toLocaleLowerCase()}`,
    LOGIN: '/login',
    CRIAR_CONTA: '/criar-conta',
    LOGOUT: '/logout',
    LOGS: '/logs',
    ERRO_403: '/erro/403',
    ERRO_503: '/erro/503',
    ERRO_404: '/erro/404',
    USUARIO_VERIFICADO: '/usuario/verificado',
    USUARIO_SENHA_REDEFINIDA: '/usuario/senha-redefinida',
    USUARIO_CONFIGURACOES: '/usuario/configuracoes',
    ETC_AJUDA: '/ajuda',
    ETC_SEGURANCA: '/seguranca',
    ETC_PRIVACIDADE: '/privacidade',
    ETC_TERMOS_DE_USO: '/termos-de-uso',
    EMPRESA_GERENCIAR: '/empresa/gerenciar',
    EMPRESA_VERIFICADA: '/empresa/verificada',
    EMPRESA_USO_E_PLANO: '/empresa/planos-e-faturas',
    EMPRESA_COLABORADORES: '/empresa/colaboradores',
    EMPRESA_CLIENTES: '/empresa/clientes',
    EMPRESA_FINANCEIRO: '/empresa/financeiro',
    EMPRESA_ACOMPANHAMENTOS: '/empresa/acompanhamentos',
    EMPRESA_NOTA_FISCAL: '/empresa/nota-fiscal',
    EMPRESA_INTEGRACAO_WHATSAPP: '/empresa/integracao-whatsapp',
    EMPRESA_AGENDAMENTOS: '/empresa/agenda',
    EMPRESA_ORCAMENTO: '/empresa/orcamento',
    EMPRESA_ORDEM_DE_SERVICO: '/empresa/ordem-de-servico',
    EMPRESA_ESTOQUE: '/empresa/estoque',
    EMPRESA_NOTIFICACOES: '/empresa/notificacoes',
    DASHBOARD: '/dashboard'
} as const;

export default ROUTES;