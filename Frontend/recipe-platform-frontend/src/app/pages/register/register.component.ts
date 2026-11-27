import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './register.component.html',
  styleUrl: './register.component.css'
})
export class RegisterComponent {

  private readonly authService = inject(AuthService);

  // Dados do formulário
  name = '';
  email = '';
  password = '';
  confirmPassword = '';

  // Estado da operação
  readonly loading = signal(false);
  readonly error = signal('');
  readonly success = signal(false);

  onSubmit(): void {

    this.error.set('');

    // Confirmar se as palavras-passe coincidem
    if (this.password !== this.confirmPassword) {
      this.error.set('As palavras-passe não coincidem.');
      return;
    }

    this.loading.set(true);

    // Enviar os dados para a WebAPI
    this.authService.register({
      name: this.name.trim(),
      email: this.email.trim(),
      password: this.password
    }).subscribe({
      next: () => {

        this.loading.set(false);
        this.success.set(true);

        // Limpar as palavras-passe após o registo
        this.password = '';
        this.confirmPassword = '';
      },
      error: err => {

        console.error('Erro no registo:', err);
        this.loading.set(false);

        if (err.status === 409) {
          this.error.set('Este email já está registado.');
        }
        else if (err.status === 400) {
          this.error.set(
            err.error?.message ?? 'Dados de registo inválidos.'
          );
        }
        else {
          this.error.set('Não foi possível criar a conta.');
        }
      }
    });
  }
}
