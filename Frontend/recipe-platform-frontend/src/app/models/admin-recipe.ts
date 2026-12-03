import { RecipeSummary } from './recipe-summary';

export interface AdminRecipe extends RecipeSummary {
  // Estado atual da receita
  status: string;

  // Motivo da rejeição, quando aplicável
  rejectionReason: string | null;
}
