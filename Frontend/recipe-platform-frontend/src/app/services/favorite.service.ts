import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { RecipeSummary } from '../models/recipe-summary';

@Injectable({
  providedIn: 'root',
})
export class FavoriteService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = 'https://localhost:7068/api/favorites';

  // Consultar os favoritos do utilizador autenticado
  getMine(): Observable<RecipeSummary[]> {
    return this.http.get<RecipeSummary[]>(this.apiUrl);
  }

  // Adicionar uma receita aos favoritos
  add(recipeId: number): Observable<{
    id: number;
    recipeId: number;
    message: string;
  }> {
    return this.http.post<{
      id: number;
      recipeId: number;
      message: string;
    }>(`${this.apiUrl}/${recipeId}`, {});
  }

  // Remover uma receita dos favoritos
  remove(recipeId: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${recipeId}`);
  }
}
