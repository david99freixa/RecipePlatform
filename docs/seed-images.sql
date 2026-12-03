-- Executar uma única vez na RecipePlatformDb, depois de aplicar a migration AddRecipeImages.
-- Só atualiza as receitas originais de demonstração que ainda não têm imagem.
-- Não cria receitas nem altera os títulos ou as imagens já atribuídas.
UPDATE r
SET r.ImageUrl = v.ImageUrl
FROM Recipes AS r
INNER JOIN Users AS u ON u.Id = r.AuthorId
INNER JOIN (VALUES
    (N'Panquecas de Aveia', N'ana.seed@recipeplatform.example', N'/images/recipes/panquecas-de-aveia.webp'),
    (N'Massa com Atum e Tomate', N'bruno.seed@recipeplatform.example', N'/images/recipes/massa-com-atum-e-tomate.webp'),
    (N'Sopa de Legumes', N'carla.seed@recipeplatform.example', N'/images/recipes/sopa-de-legumes.webp'),
    (N'Arroz de Frango', N'ana.seed@recipeplatform.example', N'/images/recipes/arroz-de-frango.webp'),
    (N'Omelete de Espinafres', N'bruno.seed@recipeplatform.example', N'/images/recipes/omelete-de-espinafres.webp'),
    (N'Bolo de Iogurte', N'carla.seed@recipeplatform.example', N'/images/recipes/bolo-de-iogurte.webp'),
    (N'Salada de Grão', N'ana.seed@recipeplatform.example', N'/images/recipes/salada-de-grao.webp'),
    (N'Salmão no Forno', N'bruno.seed@recipeplatform.example', N'/images/recipes/salmao-no-forno.webp'),
    (N'Creme de Abóbora', N'carla.seed@recipeplatform.example', N'/images/recipes/creme-de-abobora.webp'),
    (N'Tostas de Abacate', N'ana.seed@recipeplatform.example', N'/images/recipes/tostas-de-abacate.webp')
) AS v(Title, Email, ImageUrl) ON r.Title = v.Title AND u.Email = v.Email
WHERE r.ImageUrl IS NULL;

SELECT Id, Title, ImageUrl FROM Recipes ORDER BY Id;
