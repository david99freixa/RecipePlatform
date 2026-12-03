import { RecipeImageComponent } from '../../shared/recipe-image/recipe-image.component';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../services/auth.service';
import { AdminRecipeService } from '../../services/admin-recipe.service';
import { PendingRecipe } from '../../models/pending-recipe';
import { RecipeIngredient } from '../../models/recipe-detail';
import { forkJoin } from 'rxjs';
import { AdminRecipe } from '../../models/admin-recipe';
import { RecipeNotificationService } from '../../services/recipe-notification.service';

@Component({
  selector: 'app-admin-recipes',
  standalone: true,
  imports: [RecipeImageComponent, RouterLink, FormsModule],
  templateUrl: './admin-recipes.component.html',
  styleUrl: './admin-recipes.component.css',
})
export class AdminRecipesComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly adminService = inject(AdminRecipeService);

  // Receitas recebidas da WebAPI
  readonly pending = signal<PendingRecipe[]>([]);

  readonly notifications = inject(RecipeNotificationService);

  // Todas as receitas da plataforma
  readonly recipes = signal<AdminRecipe[]>([]);

  // Pesquisa e filtro por estado
  readonly searchTerm = signal('');
  readonly statusFilter = signal('All');

  // Receita que está a ser eliminada
  readonly deletingId = signal<number | null>(null);

  // Verificar se existe alguma operação em execução
  readonly busy = computed(
    () =>
      this.loading() ||
      this.approvingId() !== null ||
      this.rejectingId() !== null ||
      this.deletingId() !== null,
  );

  // Filtrar as receitas apresentadas
  readonly filteredRecipes = computed(() => {
    const search = this.searchTerm().trim().toLowerCase();
    const status = this.statusFilter();

    return this.recipes().filter((recipe) => {
      const matchesSearch =
        recipe.title.toLowerCase().includes(search) ||
        recipe.authorName.toLowerCase().includes(search);

      const matchesStatus = status === 'All' || recipe.status === status;

      return matchesSearch && matchesStatus;
    });
  });

  // Estado da página
  readonly loading = signal(true);
  readonly approvingId = signal<number | null>(null);
  readonly error = signal('');
  readonly success = signal('');

  // Receita cujo formulário de rejeição está aberto
  readonly rejectFormId = signal<number | null>(null);

  // Receita que está a ser rejeitada
  readonly rejectingId = signal<number | null>(null);

  // Motivo escrito pelo administrador
  rejectReason = '';

  ngOnInit(): void {
    // Carregar apenas para administradores
    if (this.auth.currentUser()?.role === 'Admin') {
      this.loadPending();
    } else {
      this.loading.set(false);
    }
  }

  // Carregar todas as receitas e as receitas pendentes
  loadPending(): void {
    this.loading.set(true);
    this.error.set('');

    forkJoin({
      recipes: this.adminService.getAll(),
      pending: this.adminService.getPending(),
    }).subscribe({
      next: ({ recipes, pending }) => {
        this.recipes.set(recipes);
        this.pending.set(pending);

        this.loading.set(false);
      },

      error: (err) => {
        console.error('Erro ao carregar receitas:', err);

        this.recipes.set([]);
        this.pending.set([]);

        this.error.set('Não foi possível carregar as receitas.');
        this.loading.set(false);
      },
    });
  }
  approveRecipe(id: number): void {
    // Verificar a sessão e impedir pedidos duplicados
    if (this.auth.currentUser()?.role !== 'Admin' || this.busy()) {
      return;
    }
    this.approvingId.set(id);
    this.error.set('');
    this.success.set('');

    // Pedir aprovação ao backend
    this.adminService.approve(id).subscribe({
      next: () => {
        this.approvingId.set(null);
        this.success.set('Receita aprovada com sucesso!');

        // Atualizar a lista de receitas pendentes
        this.loadPending();
      },
      error: (err) => {
        console.error('Erro ao aprovar receita:', err);
        this.approvingId.set(null);

        if (err.status === 401) {
          this.error.set('Sessão expirada. Faz Login novamente.');
        } else if (err.status === 403) {
          this.error.set('Não tens permissão para aprovar receitas.');
        } else if (err.status === 404) {
          this.error.set('A receita já não está pendente.');
        } else {
          this.error.set('Não foi possível aprovar a receita.');
        }
      },
    });
  }

  // Traduzir a dificuldade
  formatDifficulty(difficulty: string): string {
    const difficulties: Record<string, string> = {
      Easy: 'Fácil',
      Medium: 'Média',
      Hard: 'Difícil',
    };

    return difficulties[difficulty] ?? difficulty;
  }

  // Traduzir o estado da receita
  formatStatus(status: string): string {
    const statuses: Record<string, string> = {
      Approved: 'Aprovada',
      Pending: 'Pendente',
      Rejected: 'Rejeitada',
    };

    return statuses[status] ?? status;
  }

  // Apresentar ingredientes em português
  formatIngredient(item: RecipeIngredient): string {
    const units: Record<string, string> = {
      Grams: 'g',
      Kilograms: 'kg',
      Milliliters: 'ml',
      Liters: 'L',
    };

    if (item.unit === 'Units') {
      return `${item.quantity} ${item.name.toLowerCase()}`;
    }

    return `${item.quantity} ${units[item.unit] ?? item.unit} de ${item.name.toLowerCase()}`;
  }

  // Abrir o formulário de rejeição
  openRejectForm(id: number): void {
    this.rejectFormId.set(id);
    this.rejectReason = '';
    this.error.set('');
  }

  // Fechar o formulário sem rejeitar
  cancelReject(): void {
    this.rejectFormId.set(null);
    this.rejectReason = '';
  }

  // Confirmar a rejeição da receita
  rejectRecipe(id: number): void {
    // Verificar se o utilizador é administrador
    if (this.auth.currentUser()?.role !== 'Admin') {
      return;
    }

    if (this.busy()) {
      return;
    }

    const reason = this.rejectReason.trim();

    // Exigir uma justificação no formulário
    if (!reason) {
      this.error.set('Indica o motivo da rejeição.');
      return;
    }

    this.rejectingId.set(id);
    this.error.set('');
    this.success.set('');

    // Enviar a rejeição ao backend
    this.adminService.reject(id, reason).subscribe({
      next: () => {
        this.rejectingId.set(null);
        this.cancelReject();

        this.success.set('Receita rejeitada com sucesso!');

        // Atualizar a lista das receitas pendentes
        this.loadPending();
      },
      error: (err) => {
        console.error('Erro ao rejeitar receita:', err);

        this.rejectingId.set(null);

        if (err.status === 401) {
          this.error.set('Sessão expirada. Faz Login novamente.');
        } else if (err.status === 403) {
          this.error.set('Não tens permissão para rejeitar receitas.');
        } else if (err.status === 404) {
          this.error.set('A receita já não está pendente.');
        } else {
          this.error.set('Não foi possível rejeitar a receita.');
        }
      },
    });
  }

  // Eliminar definitivamente uma receita
  deleteRecipe(recipe: AdminRecipe): void {
    if (this.auth.currentUser()?.role !== 'Admin' || this.busy()) {
      return;
    }

    // Confirmar a operação antes de eliminar
    const confirmed = window.confirm(
      `Pretendes eliminar definitivamente a receita "${recipe.title}"?\n\n` +
        'Os comentários, avaliações, favoritos e revisões associados ' +
        'também serão eliminados.\n\n' +
        'Esta operação não pode ser revertida.',
    );

    if (!confirmed) {
      return;
    }

    this.cancelReject();

    this.error.set('');
    this.success.set('');

    this.deletingId.set(recipe.id);

    this.adminService.delete(recipe.id).subscribe({
      next: (response) => {
        this.deletingId.set(null);
        this.success.set(response.message);

        // Atualizar ambas as listas
        this.loadPending();
      },

      error: (err) => {
        this.deletingId.set(null);

        if (err.status === 401) {
          this.error.set('Sessão expirada. Faz Login novamente.');
        } else if (err.status === 403) {
          this.error.set('Não tens permissão para eliminar receitas.');
        } else if (err.status === 404) {
          this.error.set('Receita não encontrada.');
        } else {
          this.error.set(err.error?.message ?? 'Não foi possível eliminar a receita.');
        }
      },
    });
  }
}
