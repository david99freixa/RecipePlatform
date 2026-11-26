export interface RecipeFilter {
  // Filtros opcionais enviados à API
  search?: string;
  ingredient?: string;
  categoryId?: number | null;
  difficulty?: string;
  maxDurationMinutes?: number | null;
}
