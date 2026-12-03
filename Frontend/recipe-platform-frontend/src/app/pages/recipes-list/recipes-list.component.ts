import { RecipeImageComponent } from '../../shared/recipe-image/recipe-image.component';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { RecipeService } from '../../services/recipe.service';
import { RecipeSummary } from '../../models/recipe-summary';
import { RecipeCategory } from '../../models/recipe-category';

@Component({
  selector: 'app-recipes-list',
  standalone: true,
  imports: [RecipeImageComponent, RouterLink, FormsModule],
  templateUrl: './recipes-list.component.html',
  styleUrl: './recipes-list.component.css'
})
export class RecipesListComponent implements OnInit {

  // Service que comunica com a WebAPI
  private readonly recipeService = inject(RecipeService);

  // Dados recebidos da API
  readonly recipes = signal<RecipeSummary[]>([]);
  readonly categories = signal<RecipeCategory[]>([]);

  // Estado da página
  readonly loading = signal(true);
  readonly error = signal('');

  // Valores introduzidos nos filtros
  readonly search = signal('');
  readonly ingredient = signal('');
  readonly difficulty = signal('');
  readonly categoryId = signal<number | null>(null);
  readonly maxDurationMinutes = signal<number | null>(null);

  ngOnInit(): void {
    // Carregar as receitas e categorias ao abrir a página
    this.loadRecipes();
    this.loadCategories();
  }

  loadRecipes(): void {
    this.loading.set(true);
    this.error.set('');

    // Enviar os filtros atuais para o Service
    this.recipeService.searchRecipes({
      search: this.search(),
      ingredient: this.ingredient(),
      categoryId: this.categoryId(),
      difficulty: this.difficulty(),
      maxDurationMinutes: this.maxDurationMinutes()
    }).subscribe({
      next: data => {
        this.recipes.set(data);
        this.loading.set(false);
      },
      error: err => {
        console.error(err);
        this.error.set('Não foi possível pesquisar as receitas.');
        this.loading.set(false);
      }
    });
  }

  loadCategories(): void {
    // Obter as categorias diretamente do backend
    this.recipeService.getCategories().subscribe({
      next: data => this.categories.set(data),
      error: err => console.error('Erro nas categorias:', err)
    });
  }

  selectCategory(id: number | null): void {
    // Selecionar uma categoria e atualizar os resultados
    this.categoryId.set(id);
    this.loadRecipes();
  }

  clearFilters(): void {
    // Limpar os filtros e voltar a mostrar todas as receitas
    this.search.set('');
    this.ingredient.set('');
    this.difficulty.set('');
    this.categoryId.set(null);
    this.maxDurationMinutes.set(null);

    this.loadRecipes();
  }

  // Apresentar a dificuldade em português
  formatDifficulty(difficulty: string): string {
    const difficulties: Record<string, string> = {
      Easy: 'Fácil',
      Medium: 'Média',
      Hard: 'Difícil'
    };

    return difficulties[difficulty] ?? difficulty;
  }
}
