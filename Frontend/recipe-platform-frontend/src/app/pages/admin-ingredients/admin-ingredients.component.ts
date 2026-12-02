import { Component, OnInit, inject, signal, computed } from '@angular/core';

import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';

import { AuthService } from '../../services/auth.service';
import { AdminIngredientService } from '../../services/admin-ingredient.service';
import { Ingredient } from '../../models/ingredient';

@Component({
  selector: 'app-admin-ingredients',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './admin-ingredients.component.html',
  styleUrl: './admin-ingredients.component.css',
})
export class AdminIngredientsComponent implements OnInit {
  readonly auth = inject(AuthService);

  private readonly ingredientService = inject(AdminIngredientService);

  // Nome do novo ingrediente
  newTitle = '';

  // Lista de ingredientes
  readonly ingredients = signal<Ingredient[]>([]);

  // Contar os ingredientes por validar
  readonly pendingCount = computed(
    () => this.ingredients().filter((item) => !item.isValidated).length,
  );

  // Estados da página
  readonly loading = signal(true);
  readonly creating = signal(false);
  readonly processingId = signal<number | null>(null);

  // Mensagens de resultado
  readonly error = signal('');
  readonly success = signal('');

  // Ingrediente que pretendemos substituir
  readonly mergeSource = signal<Ingredient | null>(null);

  // ID do ingrediente que pretendemos manter
  mergeTargetId: number | null = null;

  // Ingredientes disponíveis como destino da fusão
  readonly mergeTargets = computed(() =>
    this.ingredients().filter((item) => item.isValidated && item.id !== this.mergeSource()?.id),
  );

  ngOnInit(): void {
    // Carregar a lista apenas para administradores
    if (this.auth.currentUser()?.role !== 'Admin') {
      this.loading.set(false);
      return;
    }

    this.loadIngredients();
  }

  // Consultar os ingredientes na WebAPI
  loadIngredients(): void {
    this.loading.set(true);
    this.error.set('');

    this.ingredientService.getAll().subscribe({
      next: (data) => {
        this.ingredients.set(data);
        this.loading.set(false);
      },

      error: (err: HttpErrorResponse) => {
        this.error.set(this.getErrorMessage(err));
        this.loading.set(false);
      },
    });
  }

  // Criar um novo ingrediente
  createIngredient(): void {
    if (
      this.auth.currentUser()?.role !== 'Admin' ||
      this.creating() ||
      this.loading() ||
      this.processingId() !== null ||
      this.mergeSource() !== null
    ) {
      return;
    }

    this.error.set('');
    this.success.set('');

    const title = this.newTitle.trim();

    // Validar o nome antes de enviar o pedido
    if (!title || title.length > 150) {
      this.error.set('Introduz um nome de ingrediente válido.');
      return;
    }

    this.creating.set(true);

    this.ingredientService.create(title).subscribe({
      next: () => {
        this.newTitle = '';

        this.success.set('Ingrediente criado e validado com sucesso.');

        this.creating.set(false);

        // Atualizar a lista de ingredientes
        this.loadIngredients();
      },

      error: (err: HttpErrorResponse) => {
        this.error.set(this.getErrorMessage(err));
        this.creating.set(false);
      },
    });
  }

  // Validar um ingrediente existente
  validateIngredient(ingredient: Ingredient): void {
    if (
      this.auth.currentUser()?.role !== 'Admin' ||
      ingredient.isValidated ||
      this.loading() ||
      this.creating() ||
      this.processingId() !== null
    ) {
      return;
    }

    this.error.set('');
    this.success.set('');

    this.processingId.set(ingredient.id);

    this.ingredientService.validate(ingredient.id).subscribe({
      next: (response) => {
        this.success.set(response.message);
        this.processingId.set(null);

        // Atualizar a lista e o contador
        this.loadIngredients();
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
      return 'Ingrediente não encontrado.';
    }

    if (err.status === 400 || err.status === 409) {
      return err.error?.message ?? 'Não foi possível guardar o ingrediente.';
    }

    return 'Não foi possível concluir a operação.';
  }

  // Corrigir o nome de um ingrediente por validar
  renameIngredient(ingredient: Ingredient): void {
    if (
      this.auth.currentUser()?.role !== 'Admin' ||
      ingredient.isValidated ||
      this.processingId() !== null ||
      this.creating() ||
      this.loading()
    ) {
      return;
    }

    // Pedir o nome corrigido ao administrador
    const input = window.prompt('Corrigir o nome do ingrediente:', ingredient.title);

    // Verificar se o administrador cancelou
    if (input === null) {
      return;
    }

    const title = input.trim();

    this.error.set('');
    this.success.set('');

    if (!title || title.length > 150) {
      this.error.set('Introduz um nome válido.');
      return;
    }

    this.processingId.set(ingredient.id);

    this.ingredientService.rename(ingredient.id, title).subscribe({
      next: (response) => {
        this.success.set(response.message);
        this.processingId.set(null);

        this.loadIngredients();
      },

      error: (err: HttpErrorResponse) => {
        this.error.set(this.getErrorMessage(err));
        this.processingId.set(null);
      },
    });
  }

  // Eliminar um ingrediente por validar
  deleteIngredient(ingredient: Ingredient): void {
    if (
      this.auth.currentUser()?.role !== 'Admin' ||
      ingredient.isValidated ||
      this.processingId() !== null ||
      this.creating() ||
      this.loading() ||
      this.mergeSource() !== null
    ) {
      return;
    }

    // Confirmar a eliminação
    const confirmed = window.confirm(`Pretendes eliminar o ingrediente "${ingredient.title}"?`);

    if (!confirmed) {
      return;
    }

    this.error.set('');
    this.success.set('');

    this.processingId.set(ingredient.id);

    this.ingredientService.delete(ingredient.id).subscribe({
      next: (response) => {
        this.success.set(response.message);
        this.processingId.set(null);

        // Atualizar a lista de ingredientes
        this.loadIngredients();
      },

      error: (err: HttpErrorResponse) => {
        this.error.set(this.getErrorMessage(err));
        this.processingId.set(null);
      },
    });
  }

  // Abrir o formulário de fusão
  openMerge(ingredient: Ingredient): void {
    if (
      this.auth.currentUser()?.role !== 'Admin' ||
      this.processingId() !== null ||
      this.creating() ||
      this.loading()
    ) {
      return;
    }

    this.error.set('');
    this.success.set('');

    this.mergeSource.set(ingredient);
    this.mergeTargetId = null;
  }

  // Cancelar a operação de fusão
  cancelMerge(): void {
    if (this.processingId() !== null) {
      return;
    }

    this.mergeSource.set(null);
    this.mergeTargetId = null;

    this.error.set('');
  }

  // Confirmar a fusão dos ingredientes
  confirmMerge(): void {
    const source = this.mergeSource();
    const targetId = this.mergeTargetId;

    if (
      this.auth.currentUser()?.role !== 'Admin' ||
      !source ||
      targetId === null ||
      this.processingId() !== null ||
      this.creating() ||
      this.loading()
    ) {
      return;
    }

    this.error.set('');
    this.success.set('');

    // Obter o ingrediente de destino
    const target = this.mergeTargets().find((item) => item.id === targetId);

    if (!target || source.id === target.id) {
      this.error.set('Seleciona um ingrediente de destino válido.');

      return;
    }

    // Confirmar a operação com o administrador
    const confirmed = window.confirm(
      `Pretendes substituir "${source.title}" por ` +
        `"${target.title}" em todas as receitas e revisões? ` +
        `O ingrediente "${source.title}" será eliminado.`,
    );

    if (!confirmed) {
      return;
    }

    this.processingId.set(source.id);

    this.ingredientService.merge(source.id, target.id).subscribe({
      next: (response) => {
        this.success.set(response.message);
        this.processingId.set(null);

        // Fechar o formulário
        this.mergeSource.set(null);
        this.mergeTargetId = null;

        // Atualizar os ingredientes
        this.loadIngredients();
      },

      error: (err: HttpErrorResponse) => {
        this.error.set(this.getErrorMessage(err));
        this.processingId.set(null);
      },
    });
  }
}
