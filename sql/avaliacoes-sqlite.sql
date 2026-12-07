BEGIN;

CREATE UNIQUE INDEX "AK_Profissionais_BarbeariaId_Id" ON "Profissionais" ("BarbeariaId", "Id");

CREATE TABLE "Avaliacoes" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Avaliacoes" PRIMARY KEY AUTOINCREMENT,
    "BarbeariaId" INTEGER NOT NULL REFERENCES "Barbearias" ("Id") ON DELETE CASCADE,
    "ClienteId" INTEGER NOT NULL REFERENCES "Clientes" ("Id") ON DELETE RESTRICT,
    "ProfissionalId" INTEGER NOT NULL,
    "Nota" INTEGER NOT NULL CONSTRAINT "CK_Avaliacoes_Nota" CHECK ("Nota" BETWEEN 1 AND 5),
    "Comentario" TEXT NOT NULL CONSTRAINT "CK_Avaliacoes_Comentario" CHECK (length(trim("Comentario")) BETWEEN 1 AND 500),
    "CriadaEm" TEXT NOT NULL,
    CONSTRAINT "FK_Avaliacoes_Profissionais_BarbeariaId_ProfissionalId" FOREIGN KEY ("BarbeariaId", "ProfissionalId") REFERENCES "Profissionais" ("BarbeariaId", "Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_Avaliacoes_BarbeariaId_Id" ON "Avaliacoes" ("BarbeariaId", "Id");
CREATE INDEX "IX_Avaliacoes_ClienteId" ON "Avaliacoes" ("ClienteId");
CREATE INDEX "IX_Avaliacoes_BarbeariaId_ProfissionalId" ON "Avaliacoes" ("BarbeariaId", "ProfissionalId");

COMMIT;
