import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class CommentService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = 'https://localhost:7068/api/recipes';

  // Criar comentário numa receita
  create(
    recipeId: number,
    text: string,
  ): Observable<{
    id: number;
    message: string;
  }> {
    return this.http.post<{ id: number; message: string }>(`${this.apiUrl}/${recipeId}/comments`, {
      text,
    });
  }

  // Editar comentário existente
  update(recipeId: number, commentId: number, text: string): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/${recipeId}/comments/${commentId}`, { text });
  }

  // Eliminar comentário existente
  delete(recipeId: number, commentId: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${recipeId}/comments/${commentId}`);
  }
}
