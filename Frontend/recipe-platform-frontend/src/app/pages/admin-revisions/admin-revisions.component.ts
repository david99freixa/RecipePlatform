import { RecipeImageComponent } from '../../shared/recipe-image/recipe-image.component';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthService } from '../../services/auth.service';
import { AdminRecipeService } from '../../services/admin-recipe.service';
import { PendingRevision } from '../../models/pending-revision';
import { RecipeIngredient } from '../../models/recipe-detail';

@Component({
  selector: 'app-admin-revisions',
  standalone: true,
  imports: [RecipeImageComponent, FormsModule, RouterLink],
  templateUrl: './admin-revisions.component.html',
  styleUrl: './admin-revisions.component.css',
})
export class AdminRevisionsComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly adminService = inject(AdminRecipeService);

  // Revisões que aguardam aprovação
  readonly revisions = signal<PendingRevision[]>([]);

  // Estados da página
  readonly loading = signal(true);
  readonly processingId = signal<number | null>(null);
  readonly error = signal('');
  readonly success = signal('');

  // Formulário de rejeição
  readonly rejectFormId = signal<number | null>(null);
  rejectReason = '';

  ngOnInit(): void {
    if (this.auth.currentUser()?.role === 'Admin') {
      this.loadRevisions();
    } else {
      this.loading.set(false);
    }
  }

  // Consultar as revisões pendentes
  loadRevisions(): void {
    this.loading.set(true);
    this.error.set('');

    this.adminService.getPendingRevisions().subscribe({
      next: (data) => {
        this.revisions.set(data);
        this.loading.set(false);
      },
      error: (err) => {
        console.error('Erro ao carregar revisões:', err);
        this.error.set('Não foi possível carregar as revisões.');
        this.loading.set(false);
      },
    });
  }

  // Aprovar a nova versão de uma receita
  approveRevision(revisionId: number): void {
    if (this.auth.currentUser()?.role !== 'Admin' || this.processingId() !== null) {
      return;
    }

    this.processingId.set(revisionId);
    this.error.set('');
    this.success.set('');

    this.adminService.approveRevision(revisionId).subscribe({
      next: () => {
        this.processingId.set(null);
        this.rejectFormId.set(null);

        this.success.set('Alterações aprovadas! A receita pública foi atualizada.');

        this.loadRevisions();
      },
      error: (err) => {
        console.error('Erro ao aprovar revisão:', err);
        this.processingId.set(null);
        this.showRequestError(err);
      },
    });
  }

  // Abrir o formulário de rejeição
  openRejectForm(revisionId: number): void {
    if (this.processingId() !== null) {
      return;
    }

    this.rejectFormId.set(revisionId);
    this.rejectReason = '';
    this.error.set('');
  }

  // Cancelar a rejeição
  cancelReject(): void {
    this.rejectFormId.set(null);
    this.rejectReason = '';
  }

  // Rejeitar apenas a nova versão
  rejectRevision(revisionId: number): void {
    if (this.auth.currentUser()?.role !== 'Admin' || this.processingId() !== null) {
      return;
    }

    const reason = this.rejectReason.trim();

    if (!reason) {
      this.error.set('Indica o motivo da rejeição.');
      return;
    }

    this.processingId.set(revisionId);
    this.error.set('');
    this.success.set('');

    this.adminService.rejectRevision(revisionId, reason).subscribe({
      next: () => {
        this.processingId.set(null);
        this.cancelReject();

        this.success.set('Alterações rejeitadas. A receita original mantém-se pública.');

        this.loadRevisions();
      },
      error: (err) => {
        console.error('Erro ao rejeitar revisão:', err);
        this.processingId.set(null);
        this.showRequestError(err);
      },
    });
  }

  // Apresentar os erros da API
  private showRequestError(err: any): void {
    if (err.status === 401) {
      this.error.set('Sessão expirada. Faz Login novamente.');
    } else if (err.status === 403) {
      this.error.set('Não tens permissão para esta operação.');
    } else if (err.status === 404) {
      this.error.set('A revisão já não está pendente.');
    } else {
      this.error.set('Não foi possível processar a revisão.');
    }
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

  // Apresentar os ingredientes em português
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
}
