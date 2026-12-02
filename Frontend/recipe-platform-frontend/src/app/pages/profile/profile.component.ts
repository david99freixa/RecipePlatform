import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';

import { AuthService } from '../../services/auth.service';
import { ProfileService } from '../../services/profile.service';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.css',
})
export class ProfileComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly profileService = inject(ProfileService);
  private readonly router = inject(Router);

  // Dados pessoais
  name = '';
  email = '';

  // Dados para alterar a password
  currentPassword = '';
  newPassword = '';
  confirmPassword = '';

  // Estados da página
  readonly loading = signal(true);
  readonly profileLoaded = signal(false);
  readonly savingProfile = signal(false);
  readonly savingPassword = signal(false);

  // Mensagens apresentadas ao utilizador
  readonly profileError = signal('');
  readonly profileSuccess = signal('');
  readonly passwordError = signal('');

  ngOnInit(): void {
    this.loadProfile();
  }

  // Carregar os dados pessoais através da API
  loadProfile(): void {
    this.loading.set(true);
    this.profileError.set('');

    this.profileService.getProfile().subscribe({
      next: (profile) => {
        this.name = profile.name;
        this.email = profile.email;

        // Sincronizar o nome da sessão com a base de dados
        this.auth.updateSessionName(profile.name);

        this.profileLoaded.set(true);
        this.loading.set(false);
      },

      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        this.profileLoaded.set(false);

        this.profileError.set(this.getErrorMessage(err));
      },
    });
  }

  // Atualizar os dados pessoais
  updateProfile(): void {
    this.profileError.set('');
    this.profileSuccess.set('');

    if (this.savingProfile() || this.savingPassword() || !this.profileLoaded()) {
      return;
    }

    const name = this.name.trim();
    const email = this.email.trim().toLowerCase();

    if (!name || !email) {
      this.profileError.set('Preenche todos os campos obrigatórios.');

      return;
    }

    this.savingProfile.set(true);

    this.profileService
      .updateProfile({
        name: name,
        email: email,
      })
      .subscribe({
        next: (response) => {
          // Atualizar os dados apresentados
          this.name = name;
          this.email = email;

          // Atualizar o nome no menu
          this.auth.updateSessionName(name);

          this.profileSuccess.set(response.message);
          this.savingProfile.set(false);
        },

        error: (err: HttpErrorResponse) => {
          this.profileError.set(this.getErrorMessage(err));

          this.savingProfile.set(false);
        },
      });
  }

  // Alterar a password
  changePassword(): void {
    this.passwordError.set('');

    if (this.savingPassword() || this.savingProfile() || !this.profileLoaded()) {
      return;
    }

    // Validar os campos obrigatórios
    if (!this.currentPassword || !this.newPassword || !this.confirmPassword) {
      this.passwordError.set('Preenche todos os campos.');

      return;
    }

    // Validar o tamanho da nova password
    if (this.newPassword.length < 8 || this.newPassword.length > 128 || !this.newPassword.trim()) {
      this.passwordError.set('A password deve ter entre 8 e 128 caracteres.');

      return;
    }

    // Confirmar se as passwords coincidem
    if (this.newPassword !== this.confirmPassword) {
      this.passwordError.set('As novas passwords não coincidem.');

      return;
    }

    this.savingPassword.set(true);

    this.profileService
      .changePassword({
        currentPassword: this.currentPassword,
        newPassword: this.newPassword,
      })
      .subscribe({
        next: () => {
          // Limpar os campos das passwords
          this.currentPassword = '';
          this.newPassword = '';
          this.confirmPassword = '';

          this.savingPassword.set(false);

          // Terminar a sessão após alterar a password
          this.auth.logout();

          window.alert('Password alterada com sucesso. Faz Login novamente.');

          this.router.navigateByUrl('/login');
        },

        error: (err: HttpErrorResponse) => {
          this.passwordError.set(this.getErrorMessage(err));

          this.savingPassword.set(false);
        },
      });
  }

  // Traduzir os erros da API
  private getErrorMessage(err: HttpErrorResponse): string {
    if (err.status === 401) {
      this.auth.logout();
      this.router.navigateByUrl('/login');

      return 'Sessão inválida ou expirada.';
    }

    if (err.status === 403) {
      return 'Não tens permissão para esta operação.';
    }

    if (err.status === 409) {
      return err.error?.message ?? 'Este email já está registado.';
    }

    if (err.status === 400) {
      return err.error?.message ?? 'Os dados introduzidos são inválidos.';
    }

    return 'Não foi possível concluir a operação.';
  }
}
