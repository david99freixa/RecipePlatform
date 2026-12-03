import { RecipeImageComponent } from '../../shared/recipe-image/recipe-image.component';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { AuthService } from '../../services/auth.service';
import { FavoriteService } from '../../services/favorite.service';
import { RecipeSummary } from '../../models/recipe-summary';

@Component({
  selector: 'app-favorites',
  standalone: true,
  imports: [RecipeImageComponent, RouterLink],
  templateUrl: './favorites.component.html',
  styleUrl: './favorites.component.css',
})
export class FavoritesComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly favoriteService = inject(FavoriteService);

  readonly favorites = signal<RecipeSummary[]>([]);
  readonly loading = signal(true);
  readonly removingId = signal<number | null>(null);
  readonly error = signal('');

  ngOnInit(): void {
    // Só carregar favoritos de utilizadores autenticados
    if (!this.auth.currentUser()) {
      this.loading.set(false);
      return;
    }

    this.loadFavorites();
  }

  // Consultar os favoritos na WebAPI
  loadFavorites(): void {
    this.loading.set(true);
    this.error.set('');

    this.favoriteService.getMine().subscribe({
      next: (data) => {
        this.favorites.set(data);
        this.loading.set(false);
      },
      error: (err) => {
        console.error('Erro ao carregar favoritos:', err);
        this.error.set('Não foi possível carregar os teus favoritos.');
        this.loading.set(false);
      },
    });
  }

  // Remover uma receita dos favoritos
  removeFavorite(recipeId: number): void {
    if (this.removingId() !== null || !this.auth.currentUser()) {
      return;
    }

    this.removingId.set(recipeId);
    this.error.set('');

    this.favoriteService.remove(recipeId).subscribe({
      next: () => {
        // Retirar a receita da lista apresentada
        this.favorites.update((items) => items.filter((recipe) => recipe.id !== recipeId));

        this.removingId.set(null);
      },
      error: (err) => {
        console.error('Erro ao remover favorito:', err);
        this.error.set('Não foi possível remover a receita.');
        this.removingId.set(null);
      },
    });
  }

  // Apresentar a dificuldade em português
  formatDifficulty(difficulty: string): string {
    const difficulties: Record<string, string> = {
      Easy: 'Fácil',
      Medium: 'Média',
      Hard: 'Difícil',
    };

    return difficulties[difficulty] ?? difficulty;
  }
}
