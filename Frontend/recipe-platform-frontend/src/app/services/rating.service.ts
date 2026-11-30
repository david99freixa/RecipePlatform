import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class RatingService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = 'https://localhost:7068/api/recipes';

  // Enviar uma avaliação de 1 a 5 estrelas
  create(
    recipeId: number,
    value: number,
  ): Observable<{
    id: number;
    value: number;
    message: string;
  }> {
    return this.http.post<{
      id: number;
      value: number;
      message: string;
    }>(`${this.apiUrl}/${recipeId}/ratings`, { value });
  }
}
