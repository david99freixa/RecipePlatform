import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RecipeNotificationService } from '../../services/recipe-notification.service';
import { RecipeService } from '../../services/recipe.service';
import { AuthService } from '../../services/auth.service';
import { MyRecipe } from '../../models/my-recipe';

@Component({
  selector: 'app-my-recipes',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './my-recipes.component.html',
  styleUrl: './my-recipes.component.css',
})
export class MyRecipesComponent implements OnInit {
  private readonly recipeService = inject(RecipeService);
  private readonly notifications = inject(RecipeNotificationService);

  readonly auth = inject(AuthService);

  readonly deletingId = signal<number | null>(null);
  readonly success = signal('');

  // Receitas do utilizador autenticado
  readonly recipes = signal<MyRecipe[]>([]);

  // Estado do carregamento
  readonly loading = signal(true);
  readonly error = signal('');

  ngOnInit(): void {
    // Só consultar a API quando existe uma sessão
    if (!this.auth.currentUser()) {
      this.loading.set(false);
      return;
    }

    this.loadMyRecipes();
  }

  loadMyRecipes(): void {
    const userId = this.auth.currentUser()?.userId;
    this.loading.set(true);
    this.error.set('');

    // Obter as receitas do utilizador autenticado
    this.recipeService.getMyRecipes().subscribe({
      next: (data) => {
        this.recipes.set(data);

        // Marcar as decisões apresentadas como consultadas
        this.notifications.markAsRead(data, userId);

        this.loading.set(false);
      },
      error: (err) => {
        console.error('Erro ao carregar receitas:', err);

        if (err.status === 401) {
          this.error.set('Sessão expirada. Faz Login novamente.');
        } else {
          this.error.set('Não foi possível carregar as tuas receitas.');
        }

        this.loading.set(false);
      },
    });
  }

  // Traduzir a dificuldade para português
  formatDifficulty(difficulty: string): string {
    const difficulties: Record<string, string> = {
      Easy: 'Fácil',
      Medium: 'Média',
      Hard: 'Difícil',
    };

    return difficulties[difficulty] ?? difficulty;
  }
  // Eliminar uma receita própria rejeitada
  deleteRecipe(recipe: MyRecipe): void {
    if (!this.auth.currentUser() || this.loading() || this.deletingId() !== null) {
      return;
    }
    // Confirmar antes de eliminar definitivamente
    const confirmed = window.confirm(
      `Pretendes eliminar definitivamente a receita "${recipe.title}"?`,
    );

    if (!confirmed) {
      return;
    }

    this.error.set('');
    this.success.set('');

    this.deletingId.set(recipe.id);

    this.recipeService.deleteMyRecipe(recipe.id).subscribe({
      next: (response) => {
        this.deletingId.set(null);
        this.success.set(response.message);

        // Atualizar a lista de receitas
        this.loadMyRecipes();
      },

      error: (err) => {
        this.deletingId.set(null);

        this.error.set(err.error?.message ?? 'Não foi possível eliminar a receita.');
      },
    });
  }
}
