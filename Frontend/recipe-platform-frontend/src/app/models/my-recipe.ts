export interface MyRecipe {
  id: number;
  title: string;
  description: string;
  durationInMinutes: number;
  difficulty: string;
  status: string;
  rejectionReason: string | null;
  reviewedAt: string | null;
}
