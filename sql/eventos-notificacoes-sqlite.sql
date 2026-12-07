DROP INDEX "IX_NotificacoesAgendamento_AgendamentoId";
ALTER TABLE "NotificacoesAgendamento" ADD COLUMN "CriadoEmUtc" TEXT NOT NULL DEFAULT '1970-01-01 00:00:00+00:00';
ALTER TABLE "NotificacoesAgendamento" ADD COLUMN "EnviadoParceiroEmUtc" TEXT NULL;
ALTER TABLE "NotificacoesAgendamento" ADD COLUMN "LidoEmUtc" TEXT NULL;
CREATE UNIQUE INDEX "IX_NotificacoesAgendamento_AgendamentoId_Tipo"
    ON "NotificacoesAgendamento" ("AgendamentoId", "Tipo");
CREATE INDEX "IX_NotificacoesAgendamento_AgendamentoId"
    ON "NotificacoesAgendamento" ("AgendamentoId");
