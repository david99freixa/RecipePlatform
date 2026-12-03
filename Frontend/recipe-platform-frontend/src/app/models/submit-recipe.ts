export interface RecipeIngredientInput {
  name: string;
  quantity: number;
  unit: number;
}

export interface RecipeStepInput {
  title: string;
  description: string;
  order: number;
}

export interface SubmitRecipe {
  title: string;
  imageUrl?: string | null;
  description: string;
  durationInMinutes: number;
  difficulty: number;
  categoryIds: number[];
  ingredients: RecipeIngredientInput[];
  steps: RecipeStepInput[];
}

export interface SubmitRecipeResponse {
  id: number;
  status: string;
  message: string;
}
