CREATE SCHEMA IF NOT EXISTS suru;
CREATE TABLE IF NOT EXISTS suru.accounts (
 id serial PRIMARY KEY, email text UNIQUE NOT NULL, salt bytea NOT NULL, digest bytea NOT NULL
);
CREATE TABLE IF NOT EXISTS suru.animals (
 id serial PRIMARY KEY, owner int NOT NULL REFERENCES suru.accounts,
 tag text NOT NULL CHECK (btrim(tag) <> ''), name text NOT NULL, breed text NOT NULL,
 sex text NOT NULL, born date NOT NULL, kg numeric(9,2) NOT NULL CHECK (kg > 0),
 barn text NOT NULL, status text NOT NULL, UNIQUE(owner,tag), UNIQUE(owner,id)
);
CREATE TABLE IF NOT EXISTS suru.milk (
 id serial PRIMARY KEY, owner int NOT NULL, animal int NOT NULL, day date NOT NULL,
 morning numeric(9,2) NOT NULL CHECK (morning >= 0), noon numeric(9,2) NOT NULL CHECK (noon >= 0),
 evening numeric(9,2) NOT NULL CHECK (evening >= 0), quality text NOT NULL,
 temperature numeric(9,2) NOT NULL, notes text NOT NULL,
 CHECK (morning+noon+evening>0), UNIQUE(owner,animal,day),
 FOREIGN KEY(owner,animal) REFERENCES suru.animals(owner,id)
);
CREATE TABLE IF NOT EXISTS suru.health (
 id serial PRIMARY KEY, owner int NOT NULL, animal int NOT NULL, day date NOT NULL,
 kind text NOT NULL, treatment text NOT NULL, dose text NOT NULL, temperature numeric(9,2) NOT NULL,
 notes text NOT NULL, due date, done boolean NOT NULL, CHECK(due IS NULL OR due>=day),
 FOREIGN KEY(owner,animal) REFERENCES suru.animals(owner,id)
);
CREATE INDEX IF NOT EXISTS health_owner ON suru.health(owner,animal);
CREATE TABLE IF NOT EXISTS suru.finance (
 id serial PRIMARY KEY, owner int NOT NULL REFERENCES suru.accounts, day date NOT NULL,
 kind text NOT NULL CHECK(kind IN ('Gelir','Gider')), category text NOT NULL,
 amount numeric(12,2) NOT NULL CHECK (amount>0), price numeric(12,2) NOT NULL CHECK (price>0),
 customer text NOT NULL, payment text NOT NULL
);
CREATE INDEX IF NOT EXISTS finance_owner ON suru.finance(owner,day);
