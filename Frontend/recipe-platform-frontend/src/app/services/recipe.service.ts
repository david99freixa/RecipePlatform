import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { RecipeDetail } from '../models/recipe-detail';
import { HttpParams } from '@angular/common/http';
import { RecipeFilter } from '../models/recipe-filter';
import { RecipeCategory } from '../models/recipe-category';
import { RecipeSummary } from '../models/recipe-summary';
import { SubmitRecipe, SubmitRecipeResponse } from '../models/submit-recipe';
import { MyRecipe } from '../models/my-recipe';
import { Ingredient } from '../models/ingredient';

@Injectable({
  providedIn: 'root',
})
export class RecipeService {
  // Receber o HttpClient através de Dependency Injection
  private readonly http = inject(HttpClient);

  // Endereço da nossa WebAPI
  private readonly apiUrl = 'https://localhost:7068/api/recipes';

  // Consultar todas as receitas aprovadas
  getApproved(): Observable<RecipeSummary[]> {
    return this.http.get<RecipeSummary[]>(this.apiUrl);
  }

  // Obter os detalhes de uma receita pelo ID
  getById(id: number): Observable<RecipeDetail> {
    return this.http.get<RecipeDetail>(`${this.apiUrl}/${id}`);
  }

  // Consultar as categorias disponíveis
  getCategories(): Observable<RecipeCategory[]> {
    return this.http.get<RecipeCategory[]>(`${this.apiUrl}/categories`);
  }

  // Consultar ingredientes validados para as sugestões
  getValidatedIngredients(): Observable<Ingredient[]> {
    return this.http.get<Ingredient[]>('https://localhost:7068/api/ingredients/validated');
  }

  // Pesquisar receitas com filtros opcionais
  searchRecipes(filters: RecipeFilter): Observable<RecipeSummary[]> {
    // Preparar os parâmetros da URL
    let params = new HttpParams();

    if (filters.search?.trim()) {
      params = params.set('search', filters.search.trim());
    }

    if (filters.ingredient?.trim()) {
      params = params.set('ingredient', filters.ingredient.trim());
    }

    if (filters.categoryId != null) {
      params = params.set('categoryId', filters.categoryId);
    }

    if (filters.difficulty) {
      params = params.set('difficulty', filters.difficulty);
    }

    if (filters.maxDurationMinutes != null && filters.maxDurationMinutes > 0) {
      params = params.set('maxDurationMinutes', filters.maxDurationMinutes);
    }

    // Executar o GET com os filtros
    return this.http.get<RecipeSummary[]>(this.apiUrl, { params });
  }

  // Enviar uma receita para aprovação
  submitRecipe(data: SubmitRecipe): Observable<SubmitRecipeResponse> {
    return this.http.post<SubmitRecipeResponse>(this.apiUrl, data);
  }

  // Consultar as receitas do utilizador autenticado
  getMyRecipes(): Observable<MyRecipe[]> {
    return this.http.get<MyRecipe[]>(`${this.apiUrl}/mine`);
  }

  // Enviar alterações de uma receita já aprovada
  submitRevision(
    recipeId: number,
    data: SubmitRecipe,
  ): Observable<{
    revisionId: number;
    recipeId: number;
    status: string;
    message: string;
  }> {
    return this.http.post<{
      revisionId: number;
      recipeId: number;
      status: string;
      message: string;
    }>(`${this.apiUrl}/${recipeId}/revisions`, data);
  }

  // Consultar os detalhes de uma receita do próprio utilizador
  getMyRecipeById(id: number): Observable<RecipeDetail> {
    return this.http.get<RecipeDetail>(`${this.apiUrl}/mine/${id}`);
  }

  // Eliminar uma receita própria
  deleteMyRecipe(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.apiUrl}/mine/${id}`);
  }
}
