ALTER TABLE "NotificacoesAgendamento" ADD COLUMN "DataHoraEventoUtc" TEXT NULL;
ALTER TABLE "NotificacoesAgendamento" ADD COLUMN "DataHoraAnteriorUtc" TEXT NULL;

DROP INDEX "IX_NotificacoesAgendamento_AgendamentoId_Tipo";
CREATE INDEX "IX_NotificacoesAgendamento_AgendamentoId_Tipo"
    ON "NotificacoesAgendamento" ("AgendamentoId", "Tipo");
