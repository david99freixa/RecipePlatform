import { RecipeIngredient, RecipeStep } from './recipe-detail';

export interface PendingRecipe {
  id: number;
  title: string;
  imageUrl?: string | null;
  description: string;
  authorName: string;
  durationInMinutes: number;
  difficulty: string;
  categories: string[];
  ingredients: RecipeIngredient[];
  steps: RecipeStep[];
}
