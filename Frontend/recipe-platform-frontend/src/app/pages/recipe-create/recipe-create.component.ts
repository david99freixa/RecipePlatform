import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthService } from '../../services/auth.service';
import { RecipeService } from '../../services/recipe.service';
import { RecipeCategory } from '../../models/recipe-category';
import {
  RecipeIngredientInput,
  SubmitRecipe,
  RecipeStepInput
} from '../../models/submit-recipe';

@Component({
  selector: 'app-recipe-create',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './recipe-create.component.html',
  styleUrl: './recipe-create.component.css'
})
export class RecipeCreateComponent implements OnInit {

  readonly auth = inject(AuthService);
  private readonly recipeService = inject(RecipeService);

  readonly categories = signal<RecipeCategory[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly submittedId = signal<number | null>(null);

  // Dados principais da receita
  title = '';
  description = '';
  durationInMinutes = 30;
  difficulty = 0;
  categoryIds: number[] = [];

  // Ingredientes e passos que o utilizador pode acrescentar
  ingredients: RecipeIngredientInput[] = [
    { name: '', quantity: 1, unit: 0 }
  ];

  steps: Omit<RecipeStepInput, 'order'>[] = [
    { title: '', description: '' }
  ];

  readonly units = [
    { value: 0, label: 'g' },
    { value: 1, label: 'kg' },
    { value: 2, label: 'ml' },
    { value: 3, label: 'L' },
    { value: 4, label: 'unidades' }
  ];

  ngOnInit(): void {
    // Carregar as categorias existentes na API
    this.recipeService.getCategories().subscribe({
      next: data => this.categories.set(data),
      error: () => this.error.set(
        'Não foi possível carregar as categorias.'
      )
    });
  }

  toggleCategory(id: number): void {
    // Selecionar ou retirar uma categoria
    if (this.categoryIds.includes(id)) {
      this.categoryIds = this.categoryIds.filter(x => x !== id);
    } else {
      this.categoryIds = [...this.categoryIds, id];
    }
  }

  addIngredient(): void {
    this.ingredients.push({
      name: '',
      quantity: 1,
      unit: 0
    });
  }

  removeIngredient(index: number): void {
    if (this.ingredients.length > 1) {
      this.ingredients.splice(index, 1);
    }
  }

  addStep(): void {
    this.steps.push({
      title: '',
      description: ''
    });
  }

  removeStep(index: number): void {
    if (this.steps.length > 1) {
      this.steps.splice(index, 1);
    }
  }

  submitRecipe(): void {
    if (this.loading() || !this.auth.currentUser()) {
      return;
    }

    this.error.set('');

    if (this.categoryIds.length === 0) {
      this.error.set('Seleciona pelo menos uma categoria.');
      return;
    }

    // Construir os dados que a WebAPI espera
    const data: SubmitRecipe = {
      title: this.title.trim(),
      description: this.description.trim(),
      durationInMinutes: this.durationInMinutes,
      difficulty: this.difficulty,
      categoryIds: this.categoryIds,
      ingredients: this.ingredients.map(item => ({
        name: item.name.trim(),
        quantity: item.quantity,
        unit: item.unit
      })),
      steps: this.steps.map((step, index) => ({
        title: step.title.trim(),
        description: step.description.trim(),
        order: index + 1
      }))
    };

    this.loading.set(true);

    this.recipeService.submitRecipe(data).subscribe({
      next: response => {
        this.submittedId.set(response.id);
        this.loading.set(false);
      },
      error: err => {
        console.error('Erro ao criar receita:', err);
        this.loading.set(false);

        if (err.status === 401) {
          this.error.set('Sessão expirada. Faz Login novamente.');
        } else if (err.status === 403) {
          this.error.set('Não tens permissão para criar receitas.');
        } else if (err.status === 400) {
          this.error.set(
            err.error?.message ?? 'Verifica os dados da receita.'
          );
        } else {
          this.error.set('Não foi possível enviar a receita.');
        }
      }
    });
  }
}
