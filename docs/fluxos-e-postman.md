# Como testar o projeto no Postman

## Preparação

1. Iniciar a Web API no Visual Studio com o perfil HTTPS e ambiente Development.
2. Abrir o Postman e carregar em Import.
3. Importar o ficheiro `postman/RecipePlatform.postman_collection.json`.
4. Confirmar nas variáveis da coleção que `baseUrl` é `https://localhost:7068`.
5. Executar Login Admin e Login User na pasta 01. Os tokens são guardados automaticamente nas variáveis `adminToken` e `userToken`.
6. Na pasta 02, listar receitas e categorias para preencher `publicRecipeId` e `categoryId`. Para comentários e avaliações, escolher uma receita aprovada de outro autor.

Cada pedido tem um teste que verifica o código HTTP esperado, visível em Test Results. Executar os pedidos individualmente com Send. Não executar toda a coleção de uma vez, porque alguns pedidos são alternativas ou eliminam dados.

## 1. Receitas e revisões

- Como User, submeter uma receita de teste (pasta 03). O ID fica guardado em `testRecipeId`.
- Como Admin, consultar as receitas pendentes e aprovar (pasta 06).
- Como User, submeter uma revisão. O ID fica guardado em `revisionId`.
- Como Admin, rejeitar a revisão, indicando um motivo. A receita original continua pública.
- Como User, listar as próprias receitas e confirmar o estado e motivo da última revisão.
- Submeter outra revisão e aprová-la como Admin. Confirmar que a receita pública foi atualizada.
- Como Admin, consultar e editar diretamente a receita de teste, sem uma revisão pendente.
- No final, eliminar a receita de teste como User ou Admin. Não executar os dois pedidos de eliminação sobre o mesmo ID.

Para testar a rejeição de uma receita original, criar outra receita pendente. O utilizador pode depois corrigir a receita rejeitada ou eliminá-la.

## 2. Comentários, avaliações e favoritos

Na pasta 04, utilizar uma receita aprovada de outro autor (`publicRecipeId`).

- Criar, editar e eliminar um comentário próprio. O ID do comentário é guardado em `commentId`.
- Avaliar a receita de 1 a 5. Repetir a avaliação deve devolver 409. A autoavaliação de uma receita própria aprovada também deve devolver 409.
- Adicionar uma receita aos favoritos, listar e retirar. Adicionar duas vezes deve devolver 409.

Se a conta já tiver avaliado a receita, escolher outra. Não existe um pedido para remover avaliações.

## 3. Área pessoal e utilizadores

- Na pasta 01, registar uma conta temporária e fazer Login. Os dados ficam nas variáveis `testEmail`, `testUserId` e `testToken`.
- Na pasta 05, consultar o perfil, alterar o nome/email e a password, fazer Login com a nova password e repor a anterior.
- Na pasta 08, bloquear essa conta como Admin. Confirmar que tanto o JWT anterior como um novo Login devolvem 401.
- Desbloquear a conta no final.

Utilizar a conta temporária nestes testes, para não alterar as credenciais das contas de demonstração.

## 4. Ingredientes

Na pasta 07, consultar sugestões como User e listar o catálogo como Admin.

Para testar a correção ou validação, submeter uma receita com um ingrediente novo. Escolher o ID do ingrediente pendente (`ingredientId`). Corrigir o nome antes de validar.

Para testar a eliminação, utilizar um ingrediente pendente sem associações. É possível criar uma receita com um ingrediente novo e eliminar essa receita antes da aprovação.

Para fundir ingredientes, preencher `sourceIngredientId` com o ID a eliminar e `targetIngredientId` com o ID validado a manter. Utilizar ingredientes equivalentes de teste que não apareçam juntos na mesma receita ou revisão. Confirmar que as quantidades e unidades não mudam.

## 5. Segurança e validação

| Situação | Resultado esperado |
| --- | --- |
| Aceder a uma rota Admin sem token | 401 |
| Aceder a uma rota Admin como User | 403 |
| Eliminar uma receita de outro autor | 404 |
| Enviar um ingrediente ou passo nulo | 400 |
| Rejeitar sem indicar motivo | 400 |

Os pedidos de segurança estão na pasta 09. Os testes de dados inválidos encontram-se nas pastas 03 e 06.

## 6. Fotografias

Nos pedidos de submissão, revisão ou edição administrativa de uma receita, é possível acrescentar a propriedade `imageUrl` ao JSON. Por exemplo:

```json
"imageUrl": "/images/recipes/arroz-de-frango.webp"
```

Este caminho usa uma das imagens locais do projeto. Também é possível usar um endereço HTTPS de uma fotografia externa. Para remover uma imagem, enviar `"imageUrl": null` no pedido de edição ou revisão, mantendo os restantes campos necessários.

- Criar uma receita de teste com imagem e aprová-la como Admin.
- Submeter uma revisão com outra fotografia. A imagem pública anterior deve manter-se até à aprovação.
- Aprovar a revisão e confirmar a nova imagem.
- Submeter outra revisão sem imagem, aprovar e confirmar que aparece a imagem predefinida.
- Experimentar um endereço HTTP em vez de HTTPS. A API deve devolver 400.

Os exemplos da coleção continuam válidos sem `imageUrl`, uma vez que a propriedade é opcional. Utilizar apenas receitas de teste nestas operações.

## 7. Testar no browser

Utilizar uma janela normal com a conta Admin e uma janela anónima com a conta User. Criar uma receita, aprovar, editar e rejeitar a revisão. Confirmar os contadores, o motivo de rejeição e a opção de fechar os avisos de aprovação ou rejeição das revisões com X. Os contadores são atualizados a cada 20 segundos ou durante a navegação. Pode ser necessário voltar a entrar em As minhas receitas para atualizar os cartões.

No final, eliminar apenas as receitas de teste e manter as dez receitas de demonstração.

A coleção contém 64 pedidos preparados. Os 129 testes automatizados do projeto são executados separadamente. Não guardar no GitHub os tokens que o Postman preenche durante os testes.
