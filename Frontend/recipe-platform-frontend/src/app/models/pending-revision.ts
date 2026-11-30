import { RecipeIngredient, RecipeStep } from './recipe-detail';

export interface PendingRevision {
  revisionId: number;
  recipeId: number;
  title: string;
  description: string;
  authorName: string;
  durationInMinutes: number;
  difficulty: string;
  categories: string[];
  ingredients: RecipeIngredient[];
  steps: RecipeStep[];
}
