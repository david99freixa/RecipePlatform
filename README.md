# RecipePlatform

Projeto final do curso Code Developer da Rumos.

Desenvolvi uma plataforma onde é possível consultar, pesquisar e partilhar receitas de culinária. Os utilizadores podem comentar, avaliar e guardar receitas nos favoritos. Existe também uma área de administração para gerir receitas, utilizadores e ingredientes.

O meu objetivo foi aplicar os conhecimentos que adquiri durante o curso, desde C# e bases de dados até à criação de uma aplicação web com Angular.

## Funcionalidades

### Visitante

- Consultar receitas aprovadas e os seus detalhes.
- Pesquisar por título e filtrar por ingrediente, categoria, dificuldade e duração.
- Criar uma conta e fazer Login.

### Utilizador registado

- Criar, editar e eliminar as próprias receitas.
- Adicionar, alterar ou retirar uma fotografia através de um endereço de imagem HTTPS.
- Acompanhar o estado de aprovação em **As minhas receitas**.
- Comentar e editar ou apagar os próprios comentários.
- Avaliar receitas de outros autores de 1 a 5 estrelas.
- Adicionar e retirar receitas dos favoritos.
- Alterar o nome, email e password na área pessoal.
- Receber avisos de aprovação ou rejeição das receitas e alterações.
- Fechar os avisos de aprovação ou rejeição das revisões depois de os consultar.

### Administrador

- Consultar, editar e eliminar qualquer receita.
- Aprovar ou rejeitar receitas e revisões, indicando o motivo da rejeição.
- Bloquear e desbloquear utilizadores.
- Criar, validar, corrigir, eliminar e fundir ingredientes.
- Consultar o número de receitas e revisões pendentes.

## Algumas regras de negócio

- Uma receita só fica pública depois de ser aprovada.
- Quando o autor edita uma receita aprovada, a versão anterior continua pública até à aprovação da alteração. Se esta for rejeitada, a receita original mantém-se.
- O utilizador só pode editar ou eliminar as suas próprias receitas e comentários.
- A fotografia é opcional. Se for alterada pelo autor de uma receita aprovada, a fotografia anterior mantém-se pública até à aprovação da revisão.
- Cada utilizador pode avaliar uma receita apenas uma vez e não pode avaliar as suas próprias receitas.
- Os ingredientes validados aparecem como sugestões no formulário de receitas. Ao fundir ingredientes, as quantidades e unidades são mantidas. A fusão é impedida se os dois ingredientes já estiverem na mesma receita ou revisão.
- A eliminação de uma receita é definitiva e remove também os comentários, avaliações, favoritos e revisões associados.
- Um utilizador bloqueado não pode realizar pedidos autenticados, mesmo que ainda tenha um token válido.

## Tecnologias utilizadas

- C#, .NET 10 e ASP.NET Core Web API
- Entity Framework Core e SQL Server LocalDB
- Angular 22, TypeScript, RxJS e Signals
- HTML, CSS e Bootstrap
- JWT para autenticação
- xUnit, Moq, SQLite e Vitest para testes
- Visual Studio, VS Code, Postman, Git e GitHub

## Organização do projeto

- `RecipePlatform.Domain` — entidades, enums e interfaces dos repositórios.
- `RecipePlatform.Data` — ligação à base de dados, configurações, migrations e repositórios.
- `RecipePlatform.IoC` — configuração da injeção de dependências.
- `RecipePlatform.Services` — regras de negócio, interfaces e DTOs.
- `RecipePlatform.Tests` — testes do Backend.
- `RecipePlatform.WebAPI` — Controllers, autenticação e dados iniciais (Seed).
- `Frontend/recipe-platform-frontend` — aplicação Angular.

O Angular comunica com os Controllers através da API REST. Os Controllers chamam os Services, que aplicam as regras de negócio e utilizam os repositórios para aceder aos dados.

## Como executar

### 1. Preparar o ambiente

É necessário ter o SDK .NET 10, SQL Server Express LocalDB (`MSSQLLocalDB`), Node.js compatível com Angular 22 (por exemplo, 24.15.0 ou uma versão 24.x posterior) e npm. Utilizei o Visual Studio para o Backend e o VS Code para o Angular.

Descarregar o projeto através de **Code > Download ZIP** no GitHub ou utilizar `git clone`.

### 2. Backend

A ligação à base de dados `RecipePlatformDb` está configurada no `appsettings.json` da Web API. A chave JWT não está no GitHub por motivos de segurança.

Abrir o PowerShell na raiz do projeto e executar os comandos abaixo para gerar e guardar uma chave local:

```powershell
$bytes = New-Object byte[] 48
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()
$jwtKey = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Jwt:Key" $jwtKey --project RecipePlatform.WebAPI
```

Depois:

```powershell
dotnet dev-certs https --trust
dotnet restore RecipePlatform.slnx
dotnet run --project RecipePlatform.WebAPI --launch-profile https
```

Também é possível abrir `RecipePlatform.slnx` no Visual Studio, definir `RecipePlatform.WebAPI` como Startup Project e executar com o perfil HTTPS.

A API fica disponível em `https://localhost:7068`. Ao iniciar pela primeira vez, são aplicadas as migrations e criadas dez receitas de demonstração com os respetivos dados. Não é necessário importar a minha base de dados local nem executar scripts SQL adicionais numa instalação nova.

### 3. Frontend

Com a API em execução, abrir outro terminal na raiz do projeto:

```bash
cd Frontend/recipe-platform-frontend
npm ci
npm start
```

Abrir [http://localhost:4200](http://localhost:4200). Manter a porta 4200, pois é a origem configurada no CORS da API.

## Fotografias e apresentação

A aplicação utiliza Bootstrap e CSS próprio, com uma paleta de verde e creme e um layout adaptável a diferentes tamanhos de ecrã.

As dez receitas iniciais têm imagens ilustrativas geradas com IA, guardadas localmente em `Frontend/recipe-platform-frontend/public/images/recipes`. As receitas sem fotografia, ou cuja imagem não possa ser carregada, mostram uma imagem predefinida.

O utilizador pode indicar um endereço HTTPS de uma imagem ao criar ou editar uma receita. Não existe upload de ficheiros; os endereços externos dependem da disponibilidade do site onde a imagem está alojada.

## Contas de demonstração

Estas contas são criadas pelo Seed em ambiente Development.

| Perfil | Email | Password |
| --- | --- | --- |
| Admin | admin.demo@recipeplatform.example | `AdminDemo2026!` |
| User | user.demo@recipeplatform.example | `UserDemo2026!` |

São contas fictícias para testar o projeto localmente. Não devem ser utilizadas em produção. Se a password já tiver sido alterada numa base de dados existente, o Seed não a repõe.

## Testes

Durante o desenvolvimento fiz testes no Postman e no browser. Também criei testes automatizados para as regras de negócio, os repositórios e os componentes Angular.

| Tipo de teste | Testes aprovados |
| --- | ---: |
| Services (xUnit e Moq) | 97 |
| Repositórios (SQLite em memória) | 9 |
| Angular (Vitest) | 23 |
| **Total** | **129** |

Estes foram os resultados obtidos no meu ambiente. Não significam que todo o código tenha sido testado. Os testes dos repositórios utilizam uma base de dados temporária e não alteram a base SQL Server.

Para executar os testes Backend, utilizar **Test > Test Explorer > Run All Tests** no Visual Studio ou executar na raiz do projeto:

```bash
dotnet test RecipePlatform.slnx
```

Para executar os testes Angular, na pasta do Frontend:

```bash
npm test -- --watch=false
npm run build
```

## Validação numa instalação nova

No dia 4 de dezembro de 2026, testei uma cópia descarregada do GitHub com uma base de dados LocalDB nova, sem alterar a base de dados que utilizei durante o desenvolvimento.

| Dados criados automaticamente | Quantidade |
| --- | ---: |
| Receitas aprovadas com fotografia | 10 |
| Utilizadores (3 autores e 2 contas de demonstração) | 5 |
| Comentários | 20 |
| Avaliações | 20 |
| Favoritos | 10 |
| Ingredientes | 26 |
| Categorias | 9 |
| Passos de preparação | 30 |

Confirmei a instalação do Angular com `npm ci`, as fotografias e o Login com as duas contas de demonstração. Depois de reiniciar a API, os totais mantiveram-se iguais.

## Capturas de ecrã

Alguns exemplos da aplicação durante os testes. As capturas foram feitas na minha base de dados de desenvolvimento, pelo que incluem algumas receitas e contas de teste que não fazem parte do Seed.

### Página inicial

![Página inicial](docs/screenshots/01-pagina-inicial.png)

### Detalhe de uma receita

![Detalhe de uma receita](docs/screenshots/02-detalhe-receita.png)

### Outras páginas

- [Criar receita](docs/screenshots/03-criar-receita.png)
- [As minhas receitas](docs/screenshots/04-minhas-receitas.png)
- [Os meus favoritos](docs/screenshots/05-favoritos.png)
- [Área pessoal](docs/screenshots/06-area-pessoal.png)
- [Administração de receitas](docs/screenshots/07-admin-receitas.png)
- [Gestão de ingredientes](docs/screenshots/08-admin-ingredientes.png)
- [Gestão de utilizadores](docs/screenshots/09-admin-utilizadores.png)

## Documentação

- [Coleção Postman](postman/RecipePlatform.postman_collection.json)
- [Como testar as funcionalidades no Postman](docs/fluxos-e-postman.md)
- [Modelo de dados](docs/modelo-de-dados.md)
- [Diagrama de navegação](docs/navegacao.md)

## Melhorias futuras

Gostaria de continuar a melhorar o projeto, incluindo notificações de comentários e avaliações, maior proteção contra pedidos simultâneos e a invalidação de tokens antigos após alterar a password.

Neste momento, as notificações consultadas e os avisos dispensados ficam guardados no browser. O projeto está preparado para execução local, não para produção.

---

Projeto realizado no âmbito do curso Code Developer — Rumos, com apoio do ChatGPT durante a aprendizagem e desenvolvimento.
