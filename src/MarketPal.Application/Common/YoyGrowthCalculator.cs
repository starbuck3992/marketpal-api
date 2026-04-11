using System.Collections.Concurrent;
using System.Reflection;

namespace MarketPal.Application.Common;

/// <summary>
/// Calculates Year-over-Year growth percentages on-demand using reflection.
/// Matches entity decimal properties to DTO {PropertyName}YoyGrowth properties.
/// </summary>
public static class YoyGrowthCalculator
{
    private static readonly ConcurrentDictionary<(Type Entity, Type Dto), PropertyMapping[]> Cache = new();

    /// <summary>
    /// Maps entities to DTOs with YoY growth calculated.
    /// Entities must have int FiscalYear and string Period properties.
    /// </summary>
    /// <param name="records">Records ordered by Date descending (newest first)</param>
    /// <param name="mapToDto">Function mapping entity to DTO (without growth — growth fields default to null)</param>
    /// <param name="getFiscalYear">Extract FiscalYear from entity</param>
    /// <param name="getPeriod">Extract Period from entity</param>
    /// <param name="limit">Number of DTOs to return (records may contain extras for calculation)</param>
    public static List<TDto> WithGrowth<TEntity, TDto>(
        List<TEntity> records,
        Func<TEntity, TDto> mapToDto,
        Func<TEntity, int> getFiscalYear,
        Func<TEntity, string> getPeriod,
        int limit) where TEntity : class where TDto : class
    {
        if (records.Count == 0)
            return [];

        var mappings = Cache.GetOrAdd(
            (typeof(TEntity), typeof(TDto)),
            _ => BuildMappings<TEntity, TDto>());

        // Build lookup: (Period, FiscalYear) → entity for O(1) previous-year access
        var lookup = new Dictionary<(string Period, int FiscalYear), TEntity>();
        foreach (var record in records)
        {
            var key = (getPeriod(record), getFiscalYear(record));
            lookup.TryAdd(key, record);
        }

        var result = new List<TDto>();

        foreach (var record in records)
        {
            if (result.Count >= limit) break;

            var dto = mapToDto(record);
            var prevKey = (getPeriod(record), getFiscalYear(record) - 1);

            if (lookup.TryGetValue(prevKey, out var previous))
            {
                ApplyGrowth(record, previous, dto, mappings);
            }

            result.Add(dto);
        }

        return result;
    }

    private static void ApplyGrowth<TEntity, TDto>(
        TEntity current, TEntity previous, TDto dto, PropertyMapping[] mappings)
    {
        foreach (var mapping in mappings)
        {
            var currentVal = mapping.GetEntityValue(current!);
            var previousVal = mapping.GetEntityValue(previous!);

            if (currentVal is null || previousVal is null || previousVal == 0m)
                continue;

            var growth = Math.Round(
                (currentVal.Value - previousVal.Value) / Math.Abs(previousVal.Value) * 100m, 2);

            mapping.SetDtoGrowth(dto!, growth);
        }
    }

    private static PropertyMapping[] BuildMappings<TEntity, TDto>()
    {
        var entityProps = typeof(TEntity).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(decimal) || p.PropertyType == typeof(decimal?))
            .ToDictionary(p => p.Name);

        var dtoProps = typeof(TDto).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.Name.EndsWith("YoyGrowth") && p.PropertyType == typeof(decimal?))
            .ToList();

        var mappings = new List<PropertyMapping>();

        foreach (var dtoProp in dtoProps)
        {
            var entityPropName = dtoProp.Name[..^"YoyGrowth".Length];
            if (!entityProps.TryGetValue(entityPropName, out var entityProp))
                continue;

            var isNullable = entityProp.PropertyType == typeof(decimal?);

            mappings.Add(new PropertyMapping(
                GetEntityValue: entity =>
                {
                    var val = entityProp.GetValue(entity);
                    return isNullable ? (decimal?)val : val is null ? null : (decimal)val;
                },
                SetDtoGrowth: (dto, growth) => dtoProp.SetValue(dto, growth)
            ));
        }

        return mappings.ToArray();
    }

    private record PropertyMapping(
        Func<object, decimal?> GetEntityValue,
        Action<object, decimal?> SetDtoGrowth);
}
