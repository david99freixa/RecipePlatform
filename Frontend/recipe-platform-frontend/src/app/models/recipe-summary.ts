export interface RecipeSummary {

  // Identificador da receita
  id: number;

  // Nome da receita
  title: string;
  imageUrl?: string | null;

  // Nome do autor
  authorName: string;

  // Tempo de preparação em minutos
  durationInMinutes: number;

  // Dificuldade da receita
  difficulty: string;
}
