# Orquestra: Harmonia na gestão do seu negócio

O Orquestra é um micro-SaaS completo criado pra resolver de vez a vida de quem trabalha com serviços baseados em agendamento — dentistas, psicólogos, esteticistas, consultores e basicamente qualquer profissional que precise organizar agenda, clientes e acompanhamento.

Ele entrega tudo que um negócio real precisa: fluxo completo de agendamentos e follow-ups, gestão de clientes e usuários, CRM com histórico, dashboards com KPIs, criação de orçamentos, ordens de serviço, notas fiscais, cadastros dinâmicos por tipo de profissional, integrações externas e um sistema de logs e auditorias bem estruturado.

Por trás da cortina, toda a arquitetura foi feita com muito cuidado: Clean Architecture, Vertical Slice e uma divisão de responsabilidades dentro dos Use Cases. O código é modular, organizado e já passou da marca de 700 testes (unitários + integração), garantindo que tudo funcione redondinho — do caminho feliz às validações mais enjoadas.

O projeto nasceu pra atender minha prima e o marido dela (dois super dentistas), mas cresceu pra ser flexível o suficiente pra qualquer operação que precise de uma plataforma estável, escalável e confiável.

No back-end, o sistema roda em .NET 11, com segurança forte, logs detalhados, RabbitMQ para mensageria e validações consistentes. No front-end, a aplicação usa Next.js 16, com cookies e middleware pra garantir segurança e fluxo limpo entre as telas.

Resumindo: o Orquestra é a plataforma que junta tudo o que um negócio baseado em agenda precisa — organizada, moderna e feita pra escalar sem drama.

## Documentação

- [Autenticação e autorização](docs/autenticacao-autorizacao.md)
- [BFF e requests](docs/bff-e-requests.md)
- [Instruções para a IA do projeto](AGENTS.md)