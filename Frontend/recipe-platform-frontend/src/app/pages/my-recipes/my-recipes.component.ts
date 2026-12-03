import { RecipeImageComponent } from '../../shared/recipe-image/recipe-image.component';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RecipeNotificationService } from '../../services/recipe-notification.service';
import { RecipeService } from '../../services/recipe.service';
import { AuthService } from '../../services/auth.service';
import { MyRecipe } from '../../models/my-recipe';

@Component({
  selector: 'app-my-recipes',
  standalone: true,
  imports: [RecipeImageComponent, RouterLink],
  templateUrl: './my-recipes.component.html',
  styleUrl: './my-recipes.component.css',
})
export class MyRecipesComponent implements OnInit {
  private readonly recipeService = inject(RecipeService);
  private readonly notifications = inject(RecipeNotificationService);

  readonly auth = inject(AuthService);

  readonly deletingId = signal<number | null>(null);
  readonly success = signal('');

  // Avisos de rejeição dispensados pelo utilizador
  private readonly dismissedRejections = signal<string[]>([]);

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

        // Recuperar os avisos anteriormente dispensados
        for (const recipe of data) {
          const key = this.rejectionKey(recipe);

          try {
            if (localStorage.getItem(key) === 'true') {
              this.dismissedRejections.update((keys) =>
                keys.includes(key) ? keys : [...keys, key],
              );
            }
          } catch {
            // Continuar sem recuperar os avisos guardados
          }
        }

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

  // Identificar cada decisão de rejeição
  private rejectionKey(recipe: MyRecipe): string {
    const userId = this.auth.currentUser()?.userId;

    return `recipePlatform-dismissed-${userId}-${recipe.id}-${recipe.latestRevisionReviewedAt}`;
  }

  // Verificar se o aviso já foi dispensado
  isRejectionDismissed(recipe: MyRecipe): boolean {
    return this.dismissedRejections().includes(this.rejectionKey(recipe));
  }

  // Dispensar o aviso de rejeição
  dismissRejection(recipe: MyRecipe): void {
    const key = this.rejectionKey(recipe);

    this.dismissedRejections.update((keys) => [...keys, key]);

    // Guardar a decisão no browser
    try {
      localStorage.setItem(key, 'true');
    } catch {
      // O aviso permanece escondido durante a sessão do componente
    }
  }

  // Eliminar uma receita própria
  deleteRecipe(recipe: MyRecipe): void {
    if (!this.auth.currentUser() || this.loading() || this.deletingId() !== null) {
      return;
    }

    // Informar o autor sobre as consequências da eliminação
    const confirmed = window.confirm(
      `Pretendes eliminar definitivamente a receita "${recipe.title}"?\n\n` +
        'Os comentários, avaliações, favoritos e revisões associados ' +
        'também serão eliminados.\n\n' +
        'Esta operação não pode ser revertida.',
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
