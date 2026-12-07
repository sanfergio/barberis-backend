BEGIN;

ALTER TABLE "Barbearias" ADD COLUMN "EnderecoValidado" boolean NOT NULL DEFAULT false;
ALTER TABLE "Barbearias" ADD COLUMN "AdsStatus" boolean NOT NULL DEFAULT false;

COMMIT;
