using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace MedyxHMS.Extensions
{
    /// <summary>Two kinds of input the framework lets through to a server error: a word for a tick box (the page cannot be drawn again
    /// with it) and dates at the edge of the calendar (the day before or after them does not exist). Both become an ordinary message.</summary>
    public class PlainInputBinderProvider : IModelBinderProvider
    {
        public const int FirstYear = 1800, LastYear = 2199;

        public IModelBinder? GetBinder(ModelBinderProviderContext context)
        {
            var type = context.Metadata.UnderlyingOrModelType;
            if (type == typeof(bool)) return new TickBoxBinder(new SimpleTypeModelBinder(context.Metadata.ModelType, context.Services.GetRequiredService<ILoggerFactory>()));
            if (type != typeof(DateTime)) return null;
            return new DateTimeModelBinderProvider().GetBinder(context) is { } dates ? new CalendarBinder(dates) : null;
        }

        /// <summary>Forms send 1 January 0001 back for a date nobody has entered; that is not a wrong date.</summary>
        public static bool IsPlausible(DateTime date, bool ofRecord) => date.Year is >= FirstYear and <= LastYear || (ofRecord && date == DateTime.MinValue);

        private sealed class TickBoxBinder(IModelBinder inner) : IModelBinder
        {
            public async Task BindModelAsync(ModelBindingContext context)
            {
                await inner.BindModelAsync(context);
                if (!context.Result.IsModelSet && context.ModelState.TryGetValue(context.ModelName, out var entry) && entry.Errors.Count > 0)
                    context.ModelState.SetModelValue(context.ModelName, false, "false");
            }
        }

        private sealed class CalendarBinder(IModelBinder inner) : IModelBinder
        {
            public async Task BindModelAsync(ModelBindingContext context)
            {
                await inner.BindModelAsync(context);
                if (!context.Result.IsModelSet || context.Result.Model is not DateTime date || IsPlausible(date, context.ModelMetadata.MetadataKind == ModelMetadataKind.Property)) return;
                context.ModelState.TryAddModelError(context.ModelName, $"Enter a date between {FirstYear} and {LastYear}.");
                context.Result = ModelBindingResult.Failed();
            }
        }
    }
}
