export interface MyRecipe {
  id: number;
  title: string;
  description: string;
  durationInMinutes: number;
  difficulty: string;
  status: string;
  rejectionReason: string | null;
  reviewedAt: string | null;

  // Informação sobre a última alteração
  latestRevisionStatus: string | null;
  latestRevisionRejectionReason: string | null;
  latestRevisionReviewedAt: string | null;
}
