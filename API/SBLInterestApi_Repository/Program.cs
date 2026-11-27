using SBLInterestApi.Repositories;
using SBLInterestApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<SBLInterestOptions>(builder.Configuration.GetSection("Metrics"));
builder.Services.AddSingleton<IBatchRepository, BatchRepository>();
builder.Services.AddSingleton<SBLInterestService>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = null);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseDeveloperExceptionPage();
app.UseSwagger();
app.UseSwaggerUI();

app.UseDefaultFiles();  
app.UseStaticFiles();

app.MapControllers();
app.Run();