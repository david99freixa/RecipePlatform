import { Routes } from '@angular/router';

import { RecipesListComponent } from './pages/recipes-list/recipes-list.component';
import { RecipeDetailComponent } from './pages/recipe-detail/recipe-detail.component';

export const routes: Routes = [

  // Página inicial com todas as receitas
  {
    path: '',
    component: RecipesListComponent
  },

  // Página de detalhes de uma receita
  {
    path: 'recipes/:id',
    component: RecipeDetailComponent
  },

  // Endereços desconhecidos voltam ao início
  {
    path: '**',
    redirectTo: ''
  }
];
