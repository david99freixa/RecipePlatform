import { Routes } from '@angular/router';
import { LoginComponent } from './pages/login/login.component';
import { RecipesListComponent } from './pages/recipes-list/recipes-list.component';
import { RecipeDetailComponent } from './pages/recipe-detail/recipe-detail.component';
import { RegisterComponent } from './pages/register/register.component';
import { RecipeCreateComponent } from './pages/recipe-create/recipe-create.component';
import { AdminRecipesComponent } from './pages/admin-recipes/admin-recipes.component';

export const routes: Routes = [

  // Página inicial com todas as receitas
  {
    path: '',
    component: RecipesListComponent
  },

  {
  path: 'recipes/create',
  component: RecipeCreateComponent
  },

  // Página de detalhes de uma receita
  {
    path: 'recipes/:id',
    component: RecipeDetailComponent
  },

  // Página de autenticação
  {
    path: 'login',
    component: LoginComponent
  },

  // Página de registo
  {
  path: 'register',
  component: RegisterComponent
  },

  // Painel de administração
  {
  path: 'admin/recipes',
  component: AdminRecipesComponent
  },

  // Endereços desconhecidos voltam ao início
  {
    path: '**',
    redirectTo: ''
  }
];
