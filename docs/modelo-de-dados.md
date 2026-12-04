# Modelo de dados e relações

As entidades estão na pasta `Entities` do projeto `RecipePlatform.Domain`. Utilizei o Entity Framework Core para criar as tabelas e as relações na base de dados.

| Entidade | Para que serve |
| --- | --- |
| `User` | Identidade, nome, email, hash da password, role e bloqueio. |
| `Recipe` | Receita original, autor, título, descrição, dificuldade, duração, fotografia opcional e estado de moderação. |
| `Category` | Categoria de receitas; uma receita pode ter várias categorias. |
| `Ingredient` | Catálogo de ingredientes, com indicação de validação. |
| `RecipeIngredient` | Associação entre receita e ingrediente, com quantidade e unidade. |
| `Step` | Passo de preparação da receita, com ordem, título e descrição. |
| `Comment` | Comentário de um utilizador numa receita, com texto e data de criação. |
| `Rating` | Avaliação de 1 a 5 de um utilizador numa receita. |
| `Favorite` | Associação de uma receita à lista de favoritos de um utilizador. |
| `RecipeRevision` | Versão proposta de uma receita, com dados próprios (incluindo fotografia opcional), estado e motivo de rejeição. |
| `RecipeRevisionCategory` | Associação entre revisão e categoria. |
| `RecipeRevisionIngredient` | Associação entre revisão e ingrediente, com quantidade e unidade. |
| `RecipeRevisionStep` | Passo de preparação da revisão. |

## Relações principais

```mermaid
erDiagram
    USER ||--o{ RECIPE : autoria
    RECIPE }o--o{ CATEGORY : classifica
    RECIPE ||--o{ RECIPE_INGREDIENT : inclui
    INGREDIENT ||--o{ RECIPE_INGREDIENT : identifica
    RECIPE ||--o{ STEP : prepara
    USER ||--o{ COMMENT : escreve
    RECIPE ||--o{ COMMENT : recebe
    USER ||--o{ RATING : atribui
    RECIPE ||--o{ RATING : recebe
    USER ||--o{ FAVORITE : guarda
    RECIPE ||--o{ FAVORITE : referencia
    RECIPE ||--o{ RECIPE_REVISION : tem
    RECIPE_REVISION ||--o{ RECIPE_REVISION_CATEGORY : classifica
    CATEGORY ||--o{ RECIPE_REVISION_CATEGORY : referencia
    RECIPE_REVISION ||--o{ RECIPE_REVISION_INGREDIENT : inclui
    INGREDIENT ||--o{ RECIPE_REVISION_INGREDIENT : identifica
    RECIPE_REVISION ||--o{ RECIPE_REVISION_STEP : prepara
```

No diagrama, as linhas mostram as relações entre as entidades. Ao criar uma receita é necessário indicar pelo menos uma categoria, um ingrediente e um passo.

## Regras de integridade

- O email do utilizador é único. As passwords são armazenadas como hashes.
- A avaliação e o favorito não se repetem para o mesmo par utilizador/receita.
- A associação ingrediente/receita e ingrediente/revisão é única em cada respetivo conjunto.
- O autor não pode avaliar a sua própria receita. Só receitas aprovadas são públicas.
- A revisão mantém os seus próprios ingredientes, passos, categorias e fotografia, sem alterar a receita original até à aprovação.
- `Recipe` e `RecipeRevision` têm uma propriedade opcional `ImageUrl`, com um máximo de 2048 caracteres. A migration `AddRecipeImages` cria as duas colunas.
- A eliminação definitiva de uma receita remove os dados dependentes e preserva as entidades de catálogo e os utilizadores.
- A fusão de ingredientes preserva quantidades e unidades; não é permitida quando os dois ingredientes coexistem na mesma receita ou revisão.

## Enums utilizados na API

| Enum | Valores numéricos |
| --- | --- |
| `Difficulty` | Easy = 0, Medium = 1, Hard = 2 |
| `IngredientUnit` | Grams = 0, Kilograms = 1, Milliliters = 2, Liters = 3, Units = 4 |
| `Status` | Draft = 0, Pending = 1, Approved = 2, Rejected = 3 |
| `Role` | User = 0, Admin = 1 |

Nos pedidos de criação e edição, os enums são enviados como números. Algumas respostas da API apresentam estes valores como texto. A coleção Postman contém exemplos.
