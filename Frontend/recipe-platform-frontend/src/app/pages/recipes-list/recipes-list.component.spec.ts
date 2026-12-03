import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { RecipesListComponent } from './recipes-list.component';
import { RecipeService } from '../../services/recipe.service';

// Testar o componente real, simulando apenas o serviço HTTP.
describe('RecipesListComponent', () => {
  let fixture: ComponentFixture<RecipesListComponent>;
  const api = {
    searchRecipes: vi.fn(),
    getCategories: vi.fn(),
  };

  beforeEach(async () => {
    vi.resetAllMocks();
    api.searchRecipes.mockReturnValue(of([{ id: 1, title: 'Bolo de teste', authorName: 'Autor', durationInMinutes: 20, difficulty: 'Easy' }]));
    api.getCategories.mockReturnValue(of([]));
    await TestBed.configureTestingModule({
      imports: [RecipesListComponent],
      providers: [provideRouter([]), { provide: RecipeService, useValue: api }],
    }).compileComponents();
    fixture = TestBed.createComponent(RecipesListComponent);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('apresenta as receitas recebidas', () => {
    expect(fixture.componentInstance.recipes()).toHaveLength(1);
    expect(fixture.nativeElement.textContent).toContain('Bolo de teste');
  });

  it('envia os filtros escolhidos para o serviço', () => {
    const component = fixture.componentInstance;
    component.search.set('bolo');
    component.ingredient.set('ovos');
    component.difficulty.set('Easy');
    component.maxDurationMinutes.set(30);
    component.selectCategory(2);
    expect(api.searchRecipes).toHaveBeenLastCalledWith({ search: 'bolo', ingredient: 'ovos', difficulty: 'Easy', categoryId: 2, maxDurationMinutes: 30 });
  });

  it('limpa os filtros', () => {
    const component = fixture.componentInstance;
    component.search.set('bolo');
    component.ingredient.set('ovos');
    component.difficulty.set('Easy');
    component.categoryId.set(2);
    component.maxDurationMinutes.set(30);
    component.clearFilters();
    expect(api.searchRecipes).toHaveBeenLastCalledWith({ search: '', ingredient: '', difficulty: '', categoryId: null, maxDurationMinutes: null });
  });

  it('apresenta uma mensagem quando o pedido falha', () => {
    api.searchRecipes.mockReturnValue(throwError(() => new Error('Teste')));
    fixture.componentInstance.loadRecipes();
    fixture.detectChanges();
    expect(fixture.componentInstance.loading()).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('Não foi possível pesquisar as receitas.');
  });
});
