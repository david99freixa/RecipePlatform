import { Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { EMPTY, catchError, filter, forkJoin, merge, of, switchMap, timer, exhaustMap } from 'rxjs';

import { AuthService } from './auth.service';
import { AdminRecipeService } from './admin-recipe.service';
import { RecipeService } from './recipe.service';
import { MyRecipe } from '../models/my-recipe';

@Injectable({
  providedIn: 'root',
})
export class RecipeNotificationService {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly adminService = inject(AdminRecipeService);
  private readonly recipeService = inject(RecipeService);

  readonly pendingRecipes = signal(0);
  readonly pendingRevisions = signal(0);

  private readonly myRecipes = signal<MyRecipe[]>([]);
  private readonly readDecisions = signal<string[]>([]);

  // Total de receitas e revisões pendentes
  readonly adminTotal = computed(() => this.pendingRecipes() + this.pendingRevisions());

  // Contar decisões ainda não consultadas
  readonly userTotal = computed(
    () =>
      this.myRecipes().filter((recipe) => {
        const key = this.getDecisionKey(recipe);

        return key !== null && !this.readDecisions().includes(key);
      }).length,
  );

  constructor() {
    // Atualizar quando a sessão muda
    toObservable(this.auth.currentUser)
      .pipe(
        switchMap((user) => {
          this.pendingRecipes.set(0);
          this.pendingRevisions.set(0);
          this.myRecipes.set([]);
          this.readDecisions.set([]);

          if (!user) {
            return EMPTY;
          }

          // Recuperar decisões já consultadas
          try {
            const stored = localStorage.getItem(this.storageKey(user.userId));

            this.readDecisions.set(stored ? JSON.parse(stored) : []);
          } catch {
            this.readDecisions.set([]);
          }

          // Atualizar a cada 20 segundos ou durante a navegação
          return merge(
            timer(0, 20000),
            this.router.events.pipe(filter((event) => event instanceof NavigationEnd)),
          ).pipe(
            exhaustMap(() =>
              forkJoin({
                recipes: user.role === 'Admin' ? this.adminService.getPending() : of([]),

                revisions: user.role === 'Admin' ? this.adminService.getPendingRevisions() : of([]),

                mine: this.recipeService.getMyRecipes(),
              }).pipe(catchError(() => EMPTY)),
            ),
          );
        }),

        takeUntilDestroyed(),
      )
      .subscribe((result) => {
        this.pendingRecipes.set(result.recipes.length);
        this.pendingRevisions.set(result.revisions.length);
        this.myRecipes.set(result.mine);
      });
  }

  // Identificar a última decisão sobre uma receita
  private getDecisionKey(recipe: MyRecipe): string | null {
    // Uma revisão pendente ainda não tem uma decisão
    if (recipe.latestRevisionStatus === 'Pending') {
      return null;
    }

    // Verificar decisões sobre revisões
    if (
      recipe.latestRevisionReviewedAt &&
      (recipe.latestRevisionStatus === 'Approved' || recipe.latestRevisionStatus === 'Rejected')
    ) {
      return `${recipe.id}-revision-${recipe.latestRevisionStatus}-${recipe.latestRevisionReviewedAt}`;
    }

    // Verificar decisões sobre receitas originais
    if (recipe.reviewedAt && (recipe.status === 'Approved' || recipe.status === 'Rejected')) {
      return `${recipe.id}-recipe-${recipe.status}-${recipe.reviewedAt}`;
    }

    return null;
  }

  // Guardar as decisões consultadas pelo utilizador
  markAsRead(recipes: MyRecipe[], userId: number | undefined): void {
    if (userId === undefined || this.auth.currentUser()?.userId !== userId) {
      return;
    }

    const read = new Set(this.readDecisions());

    for (const recipe of recipes) {
      const key = this.getDecisionKey(recipe);

      if (key !== null) {
        read.add(key);
      }
    }

    this.readDecisions.set([...read]);

    localStorage.setItem(this.storageKey(userId), JSON.stringify([...read]));
  }

  // Separar as notificações de cada utilizador
  private storageKey(userId: number): string {
    return `recipePlatform-readDecisions-${userId}`;
  }
}
