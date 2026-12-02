import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { RegisterRequest } from '../models/register-request';
import { LoginRequest } from '../models/login-request';
import { AuthResponse } from '../models/auth-response';

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = 'https://localhost:7068/api/auth';

  // Chave utilizada para guardar a sessão no browser
  private readonly storageKey = 'recipePlatformAuth';

  // Utilizador autenticado
  readonly currentUser = signal<AuthResponse | null>(this.loadSession());

  // Enviar email e password ao backend
  login(credentials: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.apiUrl}/login`, credentials);
  }

  // Guardar os dados depois de um login válido
  saveSession(response: AuthResponse): void {
    sessionStorage.setItem(this.storageKey, JSON.stringify(response));

    this.currentUser.set(response);
  }

  // Atualizar o nome na sessão após editar o perfil
  updateSessionName(name: string): void {
    const user = this.currentUser();

    if (!user) {
      return;
    }

    this.saveSession({
      ...user,
      name: name,
    });
  }

  // Recuperar uma sessão ainda válida
  private loadSession(): AuthResponse | null {
    const stored = sessionStorage.getItem(this.storageKey);

    if (!stored) {
      return null;
    }

    try {
      const data = JSON.parse(stored) as AuthResponse;

      if (new Date(data.expiresAt).getTime() > Date.now()) {
        return data;
      }
    } catch {
      // Sessão inválida
    }

    sessionStorage.removeItem(this.storageKey);
    return null;
  }

  // Terminar sessão
  logout(): void {
    sessionStorage.removeItem(this.storageKey);
    this.currentUser.set(null);
  }

  // Registar um novo utilizador na WebAPI
  register(data: RegisterRequest): Observable<{
    id: number;
    name: string;
    email: string;
  }> {
    return this.http.post<{
      id: number;
      name: string;
      email: string;
    }>(`${this.apiUrl}/register`, data);
  }
}
