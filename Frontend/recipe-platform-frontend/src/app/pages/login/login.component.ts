import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';

import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './login.component.html',
  styleUrl: './login.component.css'
})
export class LoginComponent {

  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  // Dados introduzidos no formulário
  email = '';
  password = '';

  readonly loading = signal(false);
  readonly error = signal('');

  onSubmit(): void {
    this.loading.set(true);
    this.error.set('');

    // Pedir autenticação à WebAPI
    this.authService.login({
      email: this.email.trim(),
      password: this.password
    }).subscribe({
      next: response => {
        // Guardar a sessão e regressar ao início
        this.authService.saveSession(response);
        this.password = '';
        this.loading.set(false);
        this.router.navigateByUrl('/');
      },
      error: err => {
        console.error('Erro de login:', err);
        this.loading.set(false);

        if (err.status === 401) {
          this.error.set('Email ou palavra-passe incorretos.');
        } else {
          this.error.set('Não foi possível iniciar sessão.');
        }
      }
    });
  }
}
