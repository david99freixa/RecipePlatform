import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../services/auth.service';
import { AdminUserService } from '../../services/admin-user.service';
import { AdminUser } from '../../models/admin-user';

@Component({
  selector: 'app-admin-users',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './admin-users.component.html',
  styleUrl: './admin-users.component.css',
})
export class AdminUsersComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly userService = inject(AdminUserService);

  // Dados e estados da página
  readonly users = signal<AdminUser[]>([]);
  readonly loading = signal(true);
  readonly processingId = signal<number | null>(null);
  readonly error = signal('');
  readonly success = signal('');

  ngOnInit(): void {
    // Carregar a lista apenas para administradores
    if (this.auth.currentUser()?.role !== 'Admin') {
      this.loading.set(false);
      return;
    }

    this.loadUsers();
  }

  // Consultar os utilizadores na WebAPI
  loadUsers(): void {
    this.loading.set(true);
    this.error.set('');

    this.userService.getAll().subscribe({
      next: (data) => {
        this.users.set(data);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        this.error.set(this.getErrorMessage(err));
      },
    });
  }

  // Bloquear ou desbloquear uma conta
  toggleBlocked(user: AdminUser): void {
    if (
      this.auth.currentUser()?.role !== 'Admin' ||
      user.role === 'Admin' ||
      this.processingId() !== null
    ) {
      return;
    }

    const action = user.isBlocked ? 'desbloquear' : 'bloquear';

    // Confirmar a operação antes de alterar a conta
    if (!window.confirm(`Queres ${action} a conta de ${user.name}?`)) {
      return;
    }

    this.processingId.set(user.id);
    this.error.set('');
    this.success.set('');

    const request = user.isBlocked
      ? this.userService.unblock(user.id)
      : this.userService.block(user.id);

    request.subscribe({
      next: () => {
        // Atualizar o estado na tabela
        this.users.update((items) =>
          items.map((item) =>
            item.id === user.id ? { ...item, isBlocked: !user.isBlocked } : item,
          ),
        );

        this.success.set(`Conta de ${user.name} alterada com sucesso.`);
        this.processingId.set(null);
      },
      error: (err: HttpErrorResponse) => {
        this.error.set(this.getErrorMessage(err));
        this.processingId.set(null);
      },
    });
  }

  // Traduzir os erros HTTP para o utilizador
  private getErrorMessage(err: HttpErrorResponse): string {
    if (err.status === 401) {
      return 'Sessão inválida ou expirada. Faz Login novamente.';
    }

    if (err.status === 403) {
      return 'Não tens permissão para esta operação.';
    }

    if (err.status === 404) {
      return 'Utilizador não encontrado.';
    }

    if (err.status === 409) {
      return err.error?.message ?? 'Esta alteração não é permitida.';
    }

    return 'Não foi possível concluir a operação.';
  }
}
