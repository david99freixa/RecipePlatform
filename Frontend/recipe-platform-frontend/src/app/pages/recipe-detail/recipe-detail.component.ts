import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';

import { RecipeService } from '../../services/recipe.service';
import { RecipeDetail, RecipeIngredient } from '../../models/recipe-detail';

@Component({
  selector: 'app-recipe-detail',
  standalone: true,
  imports: [RouterLink, DatePipe, DecimalPipe],
  templateUrl: './recipe-detail.component.html',
  styleUrl: './recipe-detail.component.css'
})
export class RecipeDetailComponent implements OnInit {

  // Injetar o Service e a rota atual
  private readonly recipeService = inject(RecipeService);
  private readonly route = inject(ActivatedRoute);

  // Guardar os detalhes e o estado da página
  readonly recipe = signal<RecipeDetail | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');

  ngOnInit(): void {

    // Obter o ID da receita a partir do URL
    const id = Number(this.route.snapshot.paramMap.get('id'));

    // Validar o ID recebido
    if (!Number.isInteger(id) || id <= 0) {
      this.error.set('ID de receita inválido.');
      this.loading.set(false);
      return;
    }

    // Pedir os detalhes à nossa WebAPI
    this.recipeService.getById(id).subscribe({

      next: data => {
        this.recipe.set(data);
        this.loading.set(false);
      },

      error: err => {
        console.error(err);
        this.error.set('Não foi possível encontrar a receita.');
        this.loading.set(false);
      }
    });
  }


  // Formatar o ingrediente para apresentação em português
  formatIngredient(item: RecipeIngredient): string {

  // Traduzir as unidades para abreviaturas
  const units: Record<string, string> = {
    Grams: 'g',
    Kilograms: 'kg',
    Liters: 'L',
    Milliliters: 'ml'
  };

  const name = item.name.toLowerCase();

  // Para unidades inteiras, mostrar apenas a quantidade
  if (item.unit === 'Units') {
    return `${item.quantity} ${name}`;
  }

  return `${item.quantity} ${units[item.unit] ?? item.unit} de ${name}`;
  }


  // Traduzir a dificuldade para português
  formatDifficulty(difficulty: string): string {
    const difficulties: Record<string, string> = {
      Easy: 'Fácil',
      Medium: 'Média',
      Hard: 'Difícil'
    };

    return difficulties[difficulty] ?? difficulty;
  }


}
