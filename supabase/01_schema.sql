-- Site de jeux vidéo : table des profils membres + sécurité.
-- Les e-mails et mots de passe sont dans auth.users (gérée par Supabase) ;
-- le mot de passe y est stocké haché avec bcrypt (colonne encrypted_password), jamais en clair.

create table if not exists public.profils (
    id          uuid primary key references auth.users (id) on delete cascade,
    identifiant text not null unique
                check (identifiant ~ '^[A-Za-z0-9_.-]{3,30}$'),
    cree_le     timestamptz not null default now()
);

-- Unicité de l'identifiant sans tenir compte des majuscules (Zerox = zerox).
create unique index if not exists profils_identifiant_minuscule
    on public.profils (lower(identifiant));

-- Sécurité par ligne : chaque membre ne peut lire que SON profil.
alter table public.profils enable row level security;

drop policy if exists "Lire son propre profil" on public.profils;
create policy "Lire son propre profil" on public.profils
    for select to authenticated
    using ((select auth.uid()) = id);

-- Droits minimaux : les visiteurs anonymes n'ont aucun accès ; un membre peut seulement lire (son profil).
revoke all on public.profils from anon, authenticated;
grant select on public.profils to authenticated;

-- La fonction de connexion ne consulte que les colonnes utiles à la recherche.
grant select (id, identifiant) on table public.profils to service_role;

-- Aucune politique insert/update/delete : impossible de modifier les profils depuis le site.

-- Création automatique du profil à l'inscription.
create or replace function public.creer_profil()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
    insert into public.profils (id, identifiant)
    values (
        new.id,
        -- Comptes créés depuis le tableau de bord (sans identifiant) : identifiant par défaut.
        coalesce(nullif(new.raw_user_meta_data ->> 'identifiant', ''),
                 'membre_' || substr(replace(new.id::text, '-', ''), 1, 8))
    );
    return new;
end;
$$;

revoke all on function public.creer_profil() from public, anon, authenticated;

drop trigger if exists a_l_inscription on auth.users;
create trigger a_l_inscription
    after insert on auth.users
    for each row execute function public.creer_profil();
