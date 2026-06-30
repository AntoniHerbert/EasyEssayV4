# ✍️ EasyEssay

Plataforma colaborativa para escrita, análise e revisão de redações com correção por IA e revisão entre pares.

> **Nota:** Este projeto é uma demo de um outro repositório privado que eu tenho. Essa demo foi desenvolvida e testada inteiramente em ambiente local antes de ser enviada ao GitHub, por isso o histórico de commits é reduzido.

## ✨ Funcionalidades

- **📝 Editor de Redações** — Criação e edição de redações com contagem de palavras e suporte a rubricas personalizadas
- **🤖 Análise por IA** — Correção automática via Groq/Llama com notas por categoria (gramática, estilo, clareza, estrutura, conteúdo, pesquisa) e anotações inline no texto
- **👥 Revisão por Pares** — Sistema completo de peer review com comentários por categoria, seleção de texto e pontuação
- **🏘️ Comunidades** — Criação de comunidades públicas/privadas com tópicos, submissão de redações e painel do líder com acompanhamento de revisões
- **🔍 Explorar** — Feed com desafios de escrita e conteúdos da comunidade
- **💬 Mensagens** — Chat direto entre usuários com sistema de amizades
- **🌐 Internacionalização** — Suporte completo a Português (BR) e Inglês
- **🌙 Tema Escuro/Claro** — Alternância de tema

## 🛠️ Stack Tecnológica

| Camada | Tecnologia |
|---|---|
| **Frontend** | React · TypeScript · Vite · TailwindCSS · shadcn/ui · Wouter |
| **Backend** | C# · .NET 9 · Entity Framework Core · Clean Architecture |
| **Banco de Dados** | PostgreSQL 15 |
| **IA** | Groq API (Llama 3.3 70B) via endpoint OpenAI-compatível |
| **Infraestrutura** | Docker · Docker Compose |

## 📁 Estrutura do Projeto

```
EasyEssayV4/
├── client/                    # Frontend React
│   └── src/
│       ├── components/        # Componentes reutilizáveis
│       ├── pages/             # Páginas da aplicação
│       ├── hooks/             # Custom hooks
│       └── lib/               # Utilitários
├── server/                    # Backend .NET 9
│   └── src/
│       ├── EasyEssay.Api/          # Controllers e configuração
│       ├── EasyEssay.Application/  # Serviços, DTOs e interfaces
│       ├── EasyEssay.Domain/       # Entidades e value objects
│       └── EasyEssay.Infrastructure/ # Repositórios, DB e IA
├── shared/                    # Schema compartilhado (Zod)
├── docker-compose.yml
├── vite.config.ts
└── .env.example
```

## 🚀 Como Executar

### Pré-requisitos

- [Docker](https://www.docker.com/) e Docker Compose
- [Node.js](https://nodejs.org/) 18+
- Uma chave de API do [Groq](https://console.groq.com/) (gratuita)

### 1. Clone o repositório

```bash
git clone https://github.com/AntoniHerbert/EasyEssayV4.git
cd EasyEssayV4
```

### 2. Configure as variáveis de ambiente

```bash
cp .env.example .env
```

Edite o `.env` e preencha:

```env
JWT_SECRET=uma_chave_secreta_longa_e_aleatoria
ENCRYPTION_KEY=0123456789abcdef0123456789abcdef
XAI_API_KEY=sua_chave_groq_aqui
```

### 3. Faça o build do frontend

```bash
npm install
npx vite build
```

### 4. Suba os containers

```bash
docker compose up -d
```

### 5. Acesse a aplicação

Abra [http://localhost:8080](http://localhost:8080) no navegador.

## 🏗️ Arquitetura do Backend

O backend segue **Clean Architecture** com 4 camadas:

| Camada | Responsabilidade |
|---|---|
| **Api** | Controllers REST, autenticação JWT, middleware |
| **Application** | Serviços de negócio, DTOs, interfaces |
| **Domain** | Entidades, value objects, enums |
| **Infrastructure** | Entity Framework, repositórios, cliente IA, WebSocket |

## 📡 Principais Endpoints da API

| Método | Rota | Descrição |
|---|---|---|
| `POST` | `/api/auth/signup` | Cadastro de usuário |
| `POST` | `/api/auth/login` | Login |
| `POST` | `/api/essays` | Criar redação |
| `POST` | `/api/essays/:id/analyze` | Análise por IA |
| `POST` | `/api/essays/:id/peer-reviews` | Criar revisão |
| `POST` | `/api/peer-reviews/:id/corrections` | Adicionar correção |
| `POST` | `/api/communities` | Criar comunidade |
| `POST` | `/api/topics/:id/submissions` | Submeter redação a um tópico |
| `GET` | `/api/explore` | Feed de conteúdos |
