import { Routes } from '@angular/router';
import { LoginComponent } from './pages/login/login.component';
import { RecipesListComponent } from './pages/recipes-list/recipes-list.component';
import { RecipeDetailComponent } from './pages/recipe-detail/recipe-detail.component';
import { RegisterComponent } from './pages/register/register.component';
import { RecipeCreateComponent } from './pages/recipe-create/recipe-create.component';
import { AdminRecipesComponent } from './pages/admin-recipes/admin-recipes.component';
import { MyRecipesComponent } from './pages/my-recipes/my-recipes.component';
import { AdminRevisionsComponent } from './pages/admin-revisions/admin-revisions.component';
import { FavoritesComponent } from './pages/favorites/favorites.component';
import { AdminUsersComponent } from './pages/admin-users/admin-users.component';
import { ProfileComponent } from './pages/profile/profile.component';
import { profileGuard } from './guards/profile.guard';
import { AdminIngredientsComponent } from './pages/admin-ingredients/admin-ingredients.component';
import { adminGuard } from './guards/admin.guard';

export const routes: Routes = [
  // Página inicial com todas as receitas
  {
    path: '',
    component: RecipesListComponent,
  },

  {
    path: 'recipes/create',
    component: RecipeCreateComponent,
  },

  // Página de detalhes de uma receita
  {
    path: 'recipes/:id',
    component: RecipeDetailComponent,
  },

  // Página de autenticação
  {
    path: 'login',
    component: LoginComponent,
  },

  // Página de registo
  {
    path: 'register',
    component: RegisterComponent,
  },

  // Painel de administração
  {
    path: 'admin/recipes',
    component: AdminRecipesComponent,
    canActivate: [adminGuard],
  },

  {
    path: 'my-recipes',
    component: MyRecipesComponent,
  },

  // Editar uma receita existente
  {
    path: 'recipes/edit/:id',
    component: RecipeCreateComponent,
  },

  // Administração das edições de receitas
  {
    path: 'admin/recipes/revisions',
    component: AdminRevisionsComponent,
    canActivate: [adminGuard],
  },

  // Favoritos do utilizador
  {
    path: 'favorites',
    component: FavoritesComponent,
  },

  // Gestão de utilizadores pelo administrador
  {
    path: 'admin/users',
    component: AdminUsersComponent,
    canActivate: [adminGuard],
  },

  // Área pessoal do utilizador autenticado
  {
    path: 'profile',
    component: ProfileComponent,
    canActivate: [profileGuard],
  },

  // Gestão de ingredientes pelo administrador
  {
    path: 'admin/ingredients',
    component: AdminIngredientsComponent,
    canActivate: [adminGuard],
  },

  // Edição direta de receitas pelo administrador
  {
    path: 'admin/recipes/edit/:id',
    component: RecipeCreateComponent,
    canActivate: [adminGuard],
    data: { adminEdit: true },
  },

  // Endereços desconhecidos voltam ao início
  {
    path: '**',
    redirectTo: '',
  },
];
