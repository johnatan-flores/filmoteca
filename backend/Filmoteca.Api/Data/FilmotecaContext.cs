using Filmoteca.Api.Models;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Filmoteca.Api.Data;

public class FilmotecaContext(DbContextOptions<FilmotecaContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<Filme> Filmes => Set<Filme>();

    // Chaves que assinam o cookie de login. No banco, sobrevivem a reinícios do container:
    // sem isso, todo restart/sono do servidor desconectaria o admin.
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var filme = modelBuilder.Entity<Filme>();

        filme.Property(f => f.Titulo).IsRequired().HasMaxLength(200);
        filme.Property(f => f.TituloOriginal).HasMaxLength(200);
        filme.Property(f => f.Review).HasMaxLength(2000);

        // Grava "Assistido" em vez de 1: banco legível e seguro se o enum mudar de ordem
        filme.Property(f => f.Status).HasConversion<string>().HasMaxLength(20);

        // Impede importar o mesmo filme do TMDB duas vezes (NULLs não conflitam)
        filme.HasIndex(f => f.TmdbId).IsUnique();

        // Regra de negócio também no banco, não só na API
        filme.ToTable(t => t.HasCheckConstraint(
            "CK_Filme_Nota", "\"Nota\" IS NULL OR \"Nota\" BETWEEN 1 AND 5"));
    }
}
