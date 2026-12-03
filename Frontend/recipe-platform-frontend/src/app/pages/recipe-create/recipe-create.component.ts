import { isRecipeImageUrl } from '../../shared/recipe-image/recipe-image-url';
import { RecipeImageComponent } from '../../shared/recipe-image/recipe-image.component';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin, map } from 'rxjs';
import { Ingredient } from '../../models/ingredient';
import { AuthService } from '../../services/auth.service';
import { RecipeService } from '../../services/recipe.service';
import { RecipeCategory } from '../../models/recipe-category';
import { RecipeIngredientInput, RecipeStepInput, SubmitRecipe } from '../../models/submit-recipe';
import { AdminRecipeService } from '../../services/admin-recipe.service';

@Component({
  selector: 'app-recipe-create',
  standalone: true,
  imports: [RecipeImageComponent, FormsModule, RouterLink],
  templateUrl: './recipe-create.component.html',
  styleUrl: './recipe-create.component.css',
})
export class RecipeCreateComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly recipeService = inject(RecipeService);
  private readonly route = inject(ActivatedRoute);
  private readonly adminRecipeService = inject(AdminRecipeService);

  readonly categories = signal<RecipeCategory[]>([]);
  readonly validatedIngredients = signal<Ingredient[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly submittedId = signal<number | null>(null);

  // Identificar uma edição administrativa
  readonly adminEditMode = signal(false);
  // Controlar se estamos a criar ou editar
  readonly editMode = signal(false);
  readonly editId = signal<number | null>(null);
  readonly loadingEdit = signal(false);
  readonly editReady = signal(false);

  // Guardar o estado da receita antes da edição
  readonly originalStatus = signal<string | null>(null);

  // Dados principais
  title = '';
  description = '';
  imageUrl = '';
  durationInMinutes = 30;
  difficulty = 0;
  categoryIds: number[] = [];

  ingredients: RecipeIngredientInput[] = [{ name: '', quantity: 1, unit: 0 }];

  steps: Omit<RecipeStepInput, 'order'>[] = [{ title: '', description: '' }];

  readonly units = [
    { value: 0, label: 'g' },
    { value: 1, label: 'kg' },
    { value: 2, label: 'ml' },
    { value: 3, label: 'L' },
    { value: 4, label: 'unidades' },
  ];

  ngOnInit(): void {
    // Identificar o modo de edição pela configuração da rota
    this.adminEditMode.set(this.route.snapshot.data['adminEdit'] === true);

    // Carregar as sugestões de ingredientes
    if (this.auth.currentUser()) {
      this.loadValidatedIngredients();
    }

    // Verificar se a rota contém o ID de uma receita
    const idText = this.route.snapshot.paramMap.get('id');

    if (idText === null) {
      // Formulário de criação
      this.loadCategories();
      return;
    }

    // Formulário de edição
    this.editMode.set(true);

    const id = Number(idText);

    if (!Number.isInteger(id) || id <= 0) {
      this.error.set('ID de receita inválido.');
      return;
    }

    this.editId.set(id);

    if (!this.auth.currentUser()) {
      return;
    }

    // Escolher o tipo de edição
    if (this.adminEditMode()) {
      if (this.auth.currentUser()?.role !== 'Admin') {
        this.error.set('Não tens permissão para editar esta receita.');
        return;
      }

      this.loadRecipeForAdminEdit(id);
    } else {
      this.loadRecipeForEdit(id);
    }
  }

  // Carregar uma receita para edição administrativa
  loadRecipeForAdminEdit(id: number): void {
    this.loadingEdit.set(true);
    this.editReady.set(false);
    this.error.set('');

    forkJoin({
      detail: this.adminRecipeService.getForEdit(id),
      categories: this.recipeService.getCategories(),
    }).subscribe({
      next: ({ detail, categories }) => {
        this.categories.set(categories);

        // Preencher os dados principais
        this.title = detail.title;
        this.description = detail.description;
        this.imageUrl = detail.imageUrl ?? '';
        this.durationInMinutes = detail.durationInMinutes;
        this.difficulty = detail.difficulty;

        // Preencher as categorias
        this.categoryIds = [...detail.categoryIds];

        // Preencher os ingredientes
        this.ingredients = detail.ingredients.map((item) => ({
          name: item.name,
          quantity: item.quantity,
          unit: item.unit,
        }));

        // Preencher os passos pela ordem correta
        this.steps = [...detail.steps]
          .sort((a, b) => a.order - b.order)
          .map((step) => ({
            title: step.title,
            description: step.description,
          }));

        this.editReady.set(true);
        this.loadingEdit.set(false);
      },

      error: (err) => {
        console.error('Erro ao carregar receita:', err);

        this.error.set(err.error?.message ?? 'Não foi possível carregar a receita para edição.');

        this.loadingEdit.set(false);
      },
    });
  }

  loadCategories(): void {
    this.recipeService.getCategories().subscribe({
      next: (data) => this.categories.set(data),
      error: () => this.error.set('Não foi possível carregar as categorias.'),
    });
  }

  // Carregar os ingredientes disponíveis para as sugestões
  loadValidatedIngredients(): void {
    this.recipeService.getValidatedIngredients().subscribe({
      next: (data) => {
        this.validatedIngredients.set(data);
      },

      error: (err) => {
        console.error('Erro ao carregar ingredientes validados:', err);
      },
    });
  }

  // Carregar a receita e preencher o formulário
  loadRecipeForEdit(id: number): void {
    this.loadingEdit.set(true);
    this.error.set('');

    forkJoin({
      detail: this.recipeService.getMyRecipeById(id),
      categories: this.recipeService.getCategories(),
      mine: this.recipeService.getMyRecipes(),
    }).subscribe({
      next: ({ detail, categories, mine }) => {
        // Procurar a receita nas receitas do utilizador
        const myRecipe = mine.find((recipe) => recipe.id === id);

        // Permitir editar apenas receitas aprovadas ou rejeitadas
        if (!myRecipe || (myRecipe.status !== 'Approved' && myRecipe.status !== 'Rejected')) {
          this.error.set('Só podes editar as tuas receitas aprovadas ou rejeitadas.');

          this.loadingEdit.set(false);
          return;
        }

        // Guardar o estado original para apresentar a mensagem correta
        this.originalStatus.set(myRecipe.status);

        this.categories.set(categories);

        // Preencher os dados principais
        this.title = detail.title;
        this.description = detail.description;
        this.imageUrl = detail.imageUrl ?? '';
        this.durationInMinutes = detail.durationInMinutes;

        const difficulties: Record<string, number> = {
          Easy: 0,
          Medium: 1,
          Hard: 2,
        };

        this.difficulty = difficulties[detail.difficulty] ?? 0;

        // Converter os nomes das categorias em IDs
        this.categoryIds = categories
          .filter((category) => detail.categories.includes(category.name))
          .map((category) => category.id);

        // Converter as unidades recebidas da API em números
        const units: Record<string, number> = {
          Grams: 0,
          Kilograms: 1,
          Milliliters: 2,
          Liters: 3,
          Units: 4,
        };

        this.ingredients = detail.ingredients.map((item) => ({
          name: item.name,
          quantity: item.quantity,
          unit: units[item.unit] ?? 4,
        }));

        // Preencher os passos pela ordem correta
        this.steps = [...detail.steps]
          .sort((a, b) => a.order - b.order)
          .map((step) => ({
            title: step.title,
            description: step.description,
          }));

        this.editReady.set(true);
        this.loadingEdit.set(false);
      },
      error: (err) => {
        console.error('Erro ao carregar receita:', err);
        this.error.set('Não foi possível carregar a receita para edição.');
        this.loadingEdit.set(false);
      },
    });
  }

  toggleCategory(id: number): void {
    if (this.categoryIds.includes(id)) {
      this.categoryIds = this.categoryIds.filter((x) => x !== id);
    } else {
      this.categoryIds = [...this.categoryIds, id];
    }
  }

  addIngredient(): void {
    this.ingredients.push({
      name: '',
      quantity: 1,
      unit: 0,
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
      description: '',
    });
  }

  removeStep(index: number): void {
    if (this.steps.length > 1) {
      this.steps.splice(index, 1);
    }
  }

  // Validar o endereço antes de enviar ou mostrar a imagem.
  hasValidImage(): boolean {
    return isRecipeImageUrl(this.imageUrl);
  }

  submitRecipe(): void {
    if (this.loading() || !this.auth.currentUser()) {
      return;
    }

    // Impedir edição administrativa sem permissões
    if (this.adminEditMode() && this.auth.currentUser()?.role !== 'Admin') {
      this.error.set('Não tens permissão para esta operação.');
      return;
    }

    if (this.editMode() && !this.editReady()) {
      return;
    }

    this.error.set('');

    if (this.categoryIds.length === 0) {
      this.error.set('Seleciona pelo menos uma categoria.');
      return;
    }

    if (this.imageUrl.trim() && !this.hasValidImage()) {
      this.error.set('Indica um endereço de imagem HTTPS válido (máximo de 2048 caracteres).');
      return;
    }

    // Preparar os dados para o Backend
    const data: SubmitRecipe = {
      title: this.title.trim(),
      description: this.description.trim(),
      imageUrl: this.imageUrl.trim() || null,
      durationInMinutes: this.durationInMinutes,
      difficulty: this.difficulty,
      categoryIds: this.categoryIds,

      ingredients: this.ingredients.map((item) => ({
        name: item.name.trim(),
        quantity: item.quantity,
        unit: item.unit,
      })),

      steps: this.steps.map((step, index) => ({
        title: step.title.trim(),
        description: step.description.trim(),
        order: index + 1,
      })),
    };

    this.loading.set(true);

    const id = this.editId();

    // Escolher entre criação, revisão e edição administrativa
    const request$ =
      id === null
        ? // Criar uma receita
          this.recipeService.submitRecipe(data).pipe(map((response) => response.id))
        : this.adminEditMode()
          ? // Editar diretamente como administrador
            this.adminRecipeService.update(id, data).pipe(map(() => id))
          : // Submeter uma nova revisão
            this.recipeService
              .submitRevision(id, data)
              .pipe(map((response) => response.revisionId));

    request$.subscribe({
      next: (savedId) => {
        this.submittedId.set(savedId);
        this.loading.set(false);
      },
      error: (err) => {
        console.error('Erro ao guardar receita:', err);
        this.loading.set(false);

        if (err.status === 401) {
          this.error.set('Sessão expirada. Faz Login novamente.');
        } else if (err.status === 403) {
          this.error.set('Não tens permissão para esta operação.');
        } else if (err.status === 409) {
          this.error.set(err.error?.message ?? 'Esta receita já tem uma edição pendente.');
        } else if (err.status === 400) {
          this.error.set(err.error?.message ?? 'Verifica os dados da receita.');
        } else {
          this.error.set('Não foi possível guardar a receita.');
        }
      },
    });
  }
}
