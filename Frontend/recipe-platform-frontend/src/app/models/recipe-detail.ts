import { RecipeSummary } from './recipe-summary';

// Dados de cada ingrediente
export interface RecipeIngredient {
  name: string;
  quantity: number;
  unit: string;
}

// Dados de cada passo da preparação
export interface RecipeStep {
  order: number;
  title: string;
  description: string;
}

// Dados de cada comentário
export interface RecipeComment {
  id: number;
  userId: number;
  authorName: string;
  text: string;
  createdAt: string;
}

// Detalhes completos de uma receita
export interface RecipeDetail extends RecipeSummary {
  authorId: number;
  description: string;
  categories: string[];
  ingredients: RecipeIngredient[];
  steps: RecipeStep[];
  comments: RecipeComment[];
  averageRating: number | null;
  ratingCount: number;
}
