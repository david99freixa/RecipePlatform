import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { PendingRevision } from '../models/pending-revision';
import { PendingRecipe } from '../models/pending-recipe';
import { AdminRecipe } from '../models/admin-recipe';
import { SubmitRecipe } from '../models/submit-recipe';

@Injectable({
  providedIn: 'root',
})
export class AdminRecipeService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = 'https://localhost:7068/api/admin/recipes';

  // Consultar as receitas pendentes
  getPending(): Observable<PendingRecipe[]> {
    return this.http.get<PendingRecipe[]>(`${this.apiUrl}/pending`);
  }

  // Aprovar uma receita pelo seu ID
  approve(id: number): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.apiUrl}/${id}/approve`, {});
  }

  // Rejeitar uma receita, indicando o motivo
  reject(id: number, reason: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.apiUrl}/${id}/reject`, { reason });
  }

  // Consultar as alterações pendentes
  getPendingRevisions(): Observable<PendingRevision[]> {
    return this.http.get<PendingRevision[]>(`${this.apiUrl}/revisions/pending`);
  }

  // Aprovar uma nova versão
  approveRevision(revisionId: number): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(
      `${this.apiUrl}/revisions/${revisionId}/approve`,
      {},
    );
  }

  // Rejeitar uma nova versão com motivo
  rejectRevision(revisionId: number, reason: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.apiUrl}/revisions/${revisionId}/reject`, {
      reason,
    });
  }

  // Consultar todas as receitas da plataforma
  getAll(): Observable<AdminRecipe[]> {
    return this.http.get<AdminRecipe[]>(this.apiUrl);
  }

  // Consultar os dados de uma receita para edição
  getForEdit(id: number): Observable<SubmitRecipe> {
    return this.http.get<SubmitRecipe>(`${this.apiUrl}/${id}`);
  }

  // Editar diretamente uma receita
  update(id: number, data: SubmitRecipe): Observable<{ message: string }> {
    return this.http.put<{ message: string }>(`${this.apiUrl}/${id}`, data);
  }

  // Eliminar uma receita
  delete(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.apiUrl}/${id}`);
  }
}
