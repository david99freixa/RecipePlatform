# Diagrama de navegação

Estes diagramas mostram as páginas da aplicação Angular e como é possível navegar entre elas. As páginas de administração são protegidas por um Guard e a API verifica as permissões do utilizador.

## Front office

```mermaid
flowchart TD
    H["/ — Receitas: pesquisa e filtros"] --> D["/recipes/:id — Detalhe"]
    H --> L["/login — Login"]
    H --> R["/register — Sign Up"]
    R --> L
    L --> S[Menu autenticado]
    S --> H
    S --> F["/favorites — Favoritos"]
    S --> M["/my-recipes — As minhas receitas"]
    S --> C["/recipes/create — Criar receita"]
    S --> P["/profile — Área pessoal"]
    M --> C
    M --> E["/recipes/edit/:id — Editar ou corrigir receita própria"]
    M --> D
    F --> D
    C --> M
    E --> M
    S --> X[Logout]
    X --> H
```

## Back office

```mermaid
flowchart TD
    A[Menu autenticado com role Admin] --> B["/admin/recipes — Gestão de receitas"]
    B --> C[Receitas pendentes: aprovar ou rejeitar]
    B --> D[Todas as receitas: pesquisar, filtrar e eliminar]
    D --> E["/admin/recipes/edit/:id — Editar diretamente"]
    E --> B
    B --> R["/admin/recipes/revisions — Revisões pendentes"]
    B --> U["/admin/users — Gestão de utilizadores"]
    B --> I["/admin/ingredients — Gestão de ingredientes"]
    R --> B
    U --> B
    I --> B
```

Utilizei o mesmo formulário para criar receitas, editar receitas próprias e editar receitas como Admin. No painel de administração, a lista de todas as receitas pode ser aberta ou fechada para facilitar o acesso às receitas pendentes. Se o endereço não existir, o utilizador volta à página inicial.

Os cartões e o detalhe apresentam fotografias quando existem. O formulário de receitas permite indicar e pré-visualizar uma imagem. Em As minhas receitas, os avisos da última revisão podem ser fechados com X.
