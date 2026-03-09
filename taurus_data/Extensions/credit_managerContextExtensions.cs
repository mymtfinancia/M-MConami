using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using taurus_data.Models.Vendor;
using taurus_data.Records;
using static taurus_data.Extensions.LinqExtensions;
using static taurus_data.Models.Vendor.DataTableAjaxRequest;

namespace taurus_data.Extensions
{
    public static class credit_ManagerContextExtensions
    {
        public static async Task<PaginationResponse<T>> GetPaginated<T>(this DbSet<T> context, PaginationRequest request, Expression<Func<T, bool>>? filterAction = null) where T : class
        {
            //Tabla.
            IQueryable<T> table = context;

            //Filtrando avanzado.
            if (filterAction is not null)
                table = table.Where(filterAction);

            //Filtrado medio.
            else if (request.Filter is not null && !string.IsNullOrWhiteSpace(request.Filter.Query))
                table = table.ContainsString(new DynamicWhere<string>(request.Filter.Key, request.Filter.Query));

            int totalFiltered = await table.CountAsync();

            //Ordenando.
            if (request.Order is not null)
                table = table.OrderBy(new DynamicOrder(request.Order.Key, request.Order.Asc));
            else
                throw new NullReferenceException(nameof(request.Order));

            //Paginando.
            table = table.Skip(request.Start).Take(request.Count);

            return new PaginationResponse<T>(request.Start, totalFiltered, await table.ToListAsync());
        }

        public static async Task<DataTableAjaxResult<T>> GetPaginatedForDataTable<T>(this IQueryable<T> query,
            DataTableProcessedModel dataTable,
            Expression<Func<T, bool>>? filterAction,
            Expression<Func<T, decimal?>>? filterSummary = null,
            Expression<Func<T, decimal?>>? filterSummary2 = null)
        {
            int totalGlobal = await query.CountAsync();
            int totalFiltered = totalGlobal;
            decimal? totalSummary = 0;
            decimal? totalSummary2 = 0;

            //Filtrando.
            if (!string.IsNullOrWhiteSpace(dataTable.Search) && filterAction is not null)
            {
                query = query.Where(filterAction);
                totalFiltered = await query.CountAsync();
            }

            //Sumarizando
            if (filterSummary != null)
                totalSummary = query.Sum(filterSummary);
            
            if (filterSummary2 != null)
                totalSummary2 = query.Sum(filterSummary2);

            //Ordenando.
            query = query.OrderBy(new DynamicOrder(dataTable.SortColumnName, dataTable.SortAscending));
            var dataResult = await query.Skip(dataTable.Start).Take(dataTable.Length).ToListAsync();

            //Devolviendo resultado.
            return new DataTableAjaxResult<T>
            {
                Draw = dataTable.Draw,
                RecordsTotal = totalGlobal,
                RecordsFiltered = totalFiltered,
                TotalSum = totalSummary,
                TotalSum2 = totalSummary2,
                Data = dataResult
            };
        }
    }
}
