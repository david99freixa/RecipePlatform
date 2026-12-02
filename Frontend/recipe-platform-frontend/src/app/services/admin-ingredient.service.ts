import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Ingredient } from '../models/ingredient';

@Injectable({
  providedIn: 'root',
})
export class AdminIngredientService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = 'https://localhost:7068/api/admin/ingredients';

  // Listar todos os ingredientes
  getAll(): Observable<Ingredient[]> {
    return this.http.get<Ingredient[]>(this.apiUrl);
  }

  // Criar um ingrediente como administrador
  create(title: string): Observable<Ingredient> {
    return this.http.post<Ingredient>(this.apiUrl, { title });
  }

  // Validar um ingrediente existente
  validate(id: number): Observable<{ message: string }> {
    return this.http.put<{ message: string }>(`${this.apiUrl}/${id}/validate`, {});
  }
  // Corrigir o nome de um ingrediente
  rename(id: number, title: string): Observable<{ message: string }> {
    return this.http.put<{ message: string }>(`${this.apiUrl}/${id}/title`, { title });
  }

  // Eliminar um ingrediente sem associações
  delete(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.apiUrl}/${id}`);
  }

  // Fundir dois ingredientes existentes
  merge(sourceId: number, targetId: number): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.apiUrl}/${sourceId}/merge/${targetId}`, {});
  }
}
