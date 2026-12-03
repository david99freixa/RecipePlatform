import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AdminRecipesComponent } from './admin-recipes.component';
import { AuthService } from '../../services/auth.service';
import { AdminRecipeService } from '../../services/admin-recipe.service';
import { RecipeNotificationService } from '../../services/recipe-notification.service';
import { AdminRecipe } from '../../models/admin-recipe';
import { AuthResponse } from '../../models/auth-response';

describe('AdminRecipesComponent', () => {
  let fixture: ComponentFixture<AdminRecipesComponent>;
  const user: AuthResponse = { userId: 902, name: 'Teste', role: 'Admin', token: 'ficticio', expiresAt: '2099-01-01T00:00:00Z' };
  const currentUser = signal<AuthResponse | null>(user);
  const api = { getAll: vi.fn(), getPending: vi.fn(), approve: vi.fn() };
  const recipes: AdminRecipe[] = [
    { id: 1, title: 'Bolo', authorName: 'Ana', durationInMinutes: 20, difficulty: 'Easy', status: 'Approved', rejectionReason: null },
    { id: 2, title: 'Sopa', authorName: 'Bruno', durationInMinutes: 30, difficulty: 'Easy', status: 'Pending', rejectionReason: null },
  ];

  beforeEach(async () => {
    vi.resetAllMocks();
    currentUser.set(user);
    api.getAll.mockReturnValue(of(recipes));
    api.getPending.mockReturnValue(of([]));
    api.approve.mockReturnValue(of({ message: 'Aprovada' }));
    await TestBed.configureTestingModule({
      imports: [AdminRecipesComponent],
      providers: [provideRouter([]), { provide: AuthService, useValue: { currentUser } },
        { provide: AdminRecipeService, useValue: api },
        { provide: RecipeNotificationService, useValue: { pendingRevisions: signal(2) } }],
    }).compileComponents();
    fixture = TestBed.createComponent(AdminRecipesComponent);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('carrega a lista e filtra pelo estado', () => {
    const component = fixture.componentInstance;
    expect(component.recipes()).toHaveLength(2);
    component.statusFilter.set('Pending');
    expect(component.filteredRecipes().map(recipe => recipe.id)).toEqual([2]);
  });

  it('pesquisa pelo nome do autor', () => {
    fixture.componentInstance.searchTerm.set(' BRUNO ');
    expect(fixture.componentInstance.filteredRecipes().map(recipe => recipe.id)).toEqual([2]);
  });

  it('mostra o número de revisões e mantém o painel fechado inicialmente', () => {
    const details = fixture.nativeElement.querySelector('details') as HTMLDetailsElement;
    expect(details.open).toBe(false);
    expect(fixture.nativeElement.querySelector('a[href="/admin/recipes/revisions"]').textContent).toContain('2');
  });

  it('não aprova receitas quando a sessão não pertence a um administrador', () => {
    currentUser.set({ ...user, role: 'User' });
    fixture.componentInstance.approveRecipe(2);
    expect(api.approve).not.toHaveBeenCalled();
  });
});
