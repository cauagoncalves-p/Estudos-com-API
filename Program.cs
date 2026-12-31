using EquipamentosApi.Data;
using EquipamentosApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// Configuração do banco (precisa vir ANTES do Build)
var connectionString = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

var app = builder.Build();

// Lista em memória (ainda não trocada pelo banco)
var equipamento = new List<Equipamento> {
    new() {Id = 1, nome = "Videogame", descricao = "Novo"},
    new() {Id = 2, nome = "Carro", descricao = "Usado"},
    new() {Id = 3, nome = "Celular", descricao = "Novo"}
};

var equipamentos_excluidos = new List<Equipamento>();

// GET /equipamentos/2 -> busca um pelo id
app.MapGet("/equipamentos/{id:int}", async (int id, AppDbContext db) =>
{
    var item = await db.Equipamentos.FindAsync(id);
    return item is null ? Results.BadRequest() : Results.Ok(); 
});

// GET /equipamentos?nome=...&descricao=... -> lista com filtros opcionais
app.MapGet("/equipamentos", async (string? nome, string? descricao, AppDbContext db) =>
{
    var query = db.Equipamentos.AsQueryable();

    if (!string.IsNullOrWhiteSpace(nome))
        query = query.Where(e => e.nome == nome);

    if (!string.IsNullOrWhiteSpace(descricao))
        query = query.Where(e => e.descricao == descricao);

    var lista = await query.ToListAsync();

    return Results.Ok(lista);
});
// GET /equipamentos/total
app.MapGet("equipamentos/total", async (AppDbContext db) =>
{
    var total = await db.Equipamentos.CountAsync();
    return Results.Ok(new { total });
});

// GET /equipamentos/excluidos -> lista só os excluídos
app.MapGet("/equipamentos/excluidos", async (AppDbContext db) =>
{
    var lista = await db.Equipamentos.IgnoreQueryFilters().Where(e => e.Excluido).ToListAsync();
    return Results.Ok(lista);
});

// POST /equipamentos -> cria um novo
app.MapPost("/equipamentos", async (Equipamento novo, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(novo.nome) || string.IsNullOrWhiteSpace(novo.descricao))
    {
        return Results.BadRequest("O campo 'nome' e 'descrição' não podem ser vazios!");
    }

    var descricaoValida = new[] { "Novo", "Usado", "Seminovo", "Em uso" };
    if (!descricaoValida.Contains(novo.descricao)) {
        return Results.BadRequest("Descrição invalída!\n Utilize as seguintes descrições " + string.Join(", ", descricaoValida));
    }

    var nomeExiste = await db.Equipamentos.AnyAsync(e => e.nome == novo.nome);
    if (nomeExiste) {
        return Results.Conflict("Nome já está no banco de dados");
    }
    novo.Id = 0;
    db.Equipamentos.Add(novo);
    await db.SaveChangesAsync();

    return Results.Created("/equipamenots/{novo.id}", novo);

});

// POST /equipamentos/3/restaurar
app.MapPost("/equipamentos/{id:int}/restaurar", async (int id, AppDbContext db) =>
{
    var existente = await db.Equipamentos.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id && e.Excluido);

    if (existente is null)
    {
        return Results.NotFound();
    }

    if (equipamento.Any(e => e.Id == id))
    {
        return Results.Conflict("Já existe um equipamento ativo com este id");
    }

    existente.Excluido = false;
    await db.SaveChangesAsync();

    return Results.Ok(existente);
});

// PUT /equipamentos/2 -> substitui o item inteiro
app.MapPut("/equipamentos/{id:int}", async (int id, Equipamento eq ,AppDbContext db) =>
{
    var existente = await db.Equipamentos.FindAsync(id);

    if (existente is null) {
        return Results.NotFound();    
    }

    if (string.IsNullOrWhiteSpace(eq.nome) || string.IsNullOrWhiteSpace(eq.descricao))
    {
        return Results.BadRequest("O 'nome' e 'descrição' são obrigatório");
    }

    var descricaoValida = new[] { "Novo", "Usado", "Seminovo", "Em uso" };
    if (!descricaoValida.Contains(eq.descricao))
    {
        return Results.BadRequest("Descrição invalída!\n Utilize as seguintes descrições " + string.Join(", ", descricaoValida));
    }

    existente.nome = eq.nome;
    existente.descricao = eq.descricao;
    await db.SaveChangesAsync();
    return Results.Ok(existente);
});

// PATCH /equipamentos/2 -> altera só os campos enviados
app.MapPatch("/equipamentos/{id:int}", async (int id, EquipamentoPatch eq, AppDbContext db) =>
{
    var existente = await db.Equipamentos.FindAsync(id);

    if (existente is null)
    {
        return Results.NotFound();
    }

    // Valida antes de alterar, para não salvar só metade da mudança
    if (eq.nome is not null && string.IsNullOrWhiteSpace(eq.nome))
    {
        return Results.BadRequest("O campo 'nome' não pode ser vazio");
    }

    if (eq.descricao is not null && string.IsNullOrWhiteSpace(eq.descricao))
    {
        return Results.BadRequest("O campo 'descricao' não pode ser vazio");
    }

    var descricaoValida = new[] { "Novo", "Usado", "Seminovo", "Em uso" };
    if (!descricaoValida.Contains(eq.descricao))
    {
        return Results.BadRequest("Descrição invalída!\n Utilize as seguintes descrições " + string.Join(", ", descricaoValida));
    }
    if (eq.nome is not null)
    {
        existente.nome = eq.nome;
    }

    if (eq.descricao is not null)
    {
        existente.descricao = eq.descricao;
    }

    return Results.Ok(existente);
});

// DELETE /equipamentos/2 -> remove (soft delete)
app.MapDelete("/equipamentos/{id:int}", async (int id, AppDbContext db) =>
{
    var existente = await db.Equipamentos.FindAsync(id);

    if (existente is null)
    {
        return Results.NotFound();
    }

    if (existente.descricao == "Em uso")
    {
        return Results.Conflict("Equipamento em uso não pode ser excluído");
    }

    existente.Excluido = true;
    await db.SaveChangesAsync();

    return Results.NoContent();
});



// Seed: insere os dados iniciais só se a tabela estiver vazia
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (!db.Equipamentos.Any())
    {
        db.Equipamentos.AddRange(
            new Equipamento { nome = "Videogame", descricao = "Novo" },
            new Equipamento { nome = "Carro", descricao = "Usado" },
            new Equipamento { nome = "Celular", descricao = "Novo" }
        );
        db.SaveChanges();
    }
}


app.Run();