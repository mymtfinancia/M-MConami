using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Extensions
{
    public static class LinqExtensions
    {
        public record DynamicOrder(string PropertyName, bool Ascending);
        public record DynamicWhere<T>(string Name, T Value) where T : class;

        public static IQueryable<T> OrderBy<T>(this IQueryable<T> source, params DynamicOrder[] sortProperties)
        {
            var expression = source.Expression;
            int count = 0;
            foreach (var item in sortProperties)
            {
                var parameter = Expression.Parameter(typeof(T), "x");
                var selector = Expression.PropertyOrField(parameter, item.PropertyName);
                var method = item.Ascending ? (count == 0 ? "OrderBy" : "ThenBy") :
                    (count == 0 ? "OrderByDescending" : "ThenByDescending");
                expression = Expression.Call(typeof(Queryable), method,
                    new Type[] { source.ElementType, selector.Type },
                    expression, Expression.Quote(Expression.Lambda(selector, parameter)));
                count++;
            }
            return count > 0 ? source.Provider.CreateQuery<T>(expression) : source;
        }

        public static IQueryable<T> ContainsString<T>(this IQueryable<T> source, DynamicWhere<string> propertyModel) where T : class
        {
            var parameter = Expression.Parameter(typeof(T), "x");
            var selector = Expression.PropertyOrField(parameter, propertyModel.Name);
            var valueConstant = Expression.Constant(propertyModel.Value, typeof(string));

            var containsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) });
            var methodCall = Expression.Call(selector, containsMethod, valueConstant);

            return source.Where(Expression.Lambda<Func<T, bool>>(methodCall, parameter));
        }
    }
}
