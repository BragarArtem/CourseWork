using Microsoft.EntityFrameworkCore;

public class RecipeService
{
    private readonly CrustContext _db;
    private readonly RecipeRepository _repo;

    public RecipeService(CrustContext db, RecipeRepository repo)
    {
        _db = db;
        _repo = repo;
    }

    public RecipeService(CrustContext db) : this(db, new RecipeRepository(db))
    {
    }

    // C1: Створення рецепта з інгредієнтами та смаками в одній транзакції
    public RecipeDetailsDto CreateRecipe(CreateRecipeRequest request)
    {
        if (request == null)
        {
            throw new ValidationException(nameof(request), "Запит на створення рецепта не може бути порожнім.");
        }

        var trimmedName = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(trimmedName))
        {
            throw new ValidationException(nameof(request.Name), "Назва рецепта не може бути порожньою.");
        }

        ValidateRecipeItemsShape(request.Items);

        var tasteIds = request.TasteIDs ?? new List<int>();
        ValidateUniqueIds(tasteIds, nameof(request.TasteIDs), "Смаки в рецепті не повинні повторюватися.");

        var ingredientIds = request.Items.Select(i => i.IngredientID).ToList();
        ValidateIngredientsExistAndActive(ingredientIds);

        if (tasteIds.Count > 0)
        {
            var existingTastes = _repo.GetExistingTasteIds(tasteIds);
            if (existingTastes.Count != tasteIds.Count)
            {
                throw new ValidationException(
                    nameof(request.TasteIDs),
                    "Один або кілька вказаних смаків не існують.");
            }
        }

        var recipe = new Recipe
        {
            Name = trimmedName,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Version = 1,
            Items = request.Items.Select(item => new RecipeItemQuantity
            {
                IngredientID = item.IngredientID,
                Quantity = item.Quantity
            }).ToList(),
            RecipeTastes = tasteIds.Select(tasteId => new RecipeTaste
            {
                TasteID = tasteId
            }).ToList()
        };

        using var tx = _db.Database.BeginTransaction();
        try
        {
            _repo.AddRecipe(recipe);
            tx.Commit();
        }
        catch (DbUpdateException ex)
        {
            tx.Rollback();
            throw DbExceptionMapper.Map(ex, nameof(Recipe));
        }

        return _repo.GetRecipeDetails(recipe.ID)
            ?? throw new NotFoundException(nameof(Recipe), $"Рецепт з ID {recipe.ID} не знайдено після створення.");
    }

    // C2: Заміна складу рецепта з перевіркою версії (оптимістичне блокування через лічильник Version)
    public RecipeDetailsDto ReplaceRecipeItems(int recipeId, UpdateRecipeItemsRequest request)
    {
        if (request == null)
        {
            throw new ValidationException(nameof(request), "Запит на оновлення складу рецепта не може бути порожнім.");
        }

        if (request.ExpectedVersion <= 0)
        {
            throw new ValidationException(nameof(request.ExpectedVersion), "Очікувана версія рецепта має бути більшою за 0.");
        }

        ValidateRecipeItemsShape(request.Items);

        var ingredientIds = request.Items.Select(i => i.IngredientID).ToList();

        using var tx = _db.Database.BeginTransaction();
        try
        {
            // Перша дія в транзакції: умовне оновлення версії блокує рядок рецепта
            int updatedRows = _repo.TryIncrementVersion(recipeId, request.ExpectedVersion);
            if (updatedRows == 0)
            {
                tx.Rollback();
                throw new ConflictException(
                    nameof(Recipe),
                    $"Рецепт з ID {recipeId} був змінений іншим запитом або не існує.");
            }

            ValidateIngredientsExistAndActive(ingredientIds);

            var newItems = request.Items.Select(item => new RecipeItemQuantity
            {
                RecipeID = recipeId,
                IngredientID = item.IngredientID,
                Quantity = item.Quantity
            }).ToList();

            _repo.ReplaceRecipeItems(recipeId, newItems);
            tx.Commit();
        }
        catch (DbUpdateException ex)
        {
            tx.Rollback();
            throw DbExceptionMapper.Map(ex, nameof(Recipe));
        }
        catch (ValidationException)
        {
            tx.Rollback();
            throw;
        }

        return _repo.GetRecipeDetails(recipeId)
            ?? throw new NotFoundException(nameof(Recipe), $"Рецепт з ID {recipeId} не знайдено після оновлення.");
    }

    // C3: Hard delete рецепта (тихий успіх, якщо рецепта вже немає)
    public void DeleteRecipe(int recipeId)
    {
        using var tx = _db.Database.BeginTransaction();
        try
        {
            _repo.DeleteRecipe(recipeId);
            tx.Commit();
        }
        catch (DbUpdateException ex)
        {
            tx.Rollback();
            throw DbExceptionMapper.Map(ex, nameof(Recipe));
        }
    }

    // C4.1: Простий запит — рецепти за смаком з пагінацією
    public List<RecipeByTasteDto> GetRecipesByTaste(string tasteName, int pageNumber, int pageSize)
    {
        if (string.IsNullOrWhiteSpace(tasteName))
        {
            throw new ValidationException(nameof(tasteName), "Назва смаку для пошуку не може бути порожньою.");
        }

        if (pageNumber <= 0)
        {
            throw new ValidationException(nameof(pageNumber), "Номер сторінки має бути більшим за 0.");
        }

        if (pageSize <= 0)
        {
            throw new ValidationException(nameof(pageSize), "Розмір сторінки має бути більшим за 0.");
        }

        return _repo.GetRecipesByTaste(tasteName.Trim(), pageNumber, pageSize);
    }

    // C4.2: Простий запит — один рецепт з переліком інгредієнтів (включаючи архівовані)
    public RecipeDetailsDto GetRecipeDetails(int recipeId)
    {
        return _repo.GetRecipeDetails(recipeId)
            ?? throw new NotFoundException(nameof(Recipe), $"Рецепт з ID {recipeId} не знайдено.");
    }

    // C5: Аналітичний запит — собівартість рецептів та рейтинг у межах смаку
    public List<RecipeCostRow> GetRecipeCostAnalytics()
    {
        return _repo.GetRecipeCostAnalytics();
    }

    // Спільна валідація структури рядків складу (використовується в C1 та C2)
    private static void ValidateRecipeItemsShape(List<RecipeItemRequest>? items)
    {
        if (items == null || items.Count == 0)
        {
            throw new ValidationException("Items", "Рецепт повинен містити щонайменше один інгредієнт.");
        }

        var seen = new HashSet<int>();
        foreach (var item in items)
        {
            if (item.Quantity <= 0)
            {
                throw new ValidationException(nameof(item.Quantity), "Кількість кожного інгредієнта в рецепті має бути більшою за 0.");
            }

            if (!seen.Add(item.IngredientID))
            {
                throw new ValidationException(nameof(item.IngredientID), $"Інгредієнт з ID {item.IngredientID} вказано в рецепті більше одного разу.");
            }
        }
    }

    private static void ValidateUniqueIds(List<int> ids, string fieldName, string errorMessage)
    {
        var seen = new HashSet<int>();
        foreach (var id in ids)
        {
            if (!seen.Add(id))
            {
                throw new ValidationException(fieldName, errorMessage);
            }
        }
    }

    private void ValidateIngredientsExistAndActive(List<int> ingredientIds)
    {
        var activeIds = _repo.GetActiveIngredientIds(ingredientIds);
        if (activeIds.Count != ingredientIds.Count)
        {
            throw new ValidationException(
                "Items",
                "Один або кілька інгредієнтів не існують або перебувають в архіві.");
        }
    }
}
