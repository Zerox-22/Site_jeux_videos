const allowedOrigins = new Set(["https://zerox-22.github.io"]);
const noUserId = "9a7b3005-f7a1-4e51-95bd-afae196b0a73";

const projectUrl = Deno.env.get("SUPABASE_URL");
const serviceKey = Deno.env.get("SUPABASE_SERVICE_ROLE_KEY");
const anonKey = Deno.env.get("SUPABASE_ANON_KEY");

function originAllowed(origin: string): boolean {
  return allowedOrigins.has(origin) || /^https?:\/\/localhost(?::[0-9]{1,5})?$/.test(origin);
}

async function findEmail(identifier: string): Promise<string | undefined> {
  const adminHeaders = {
    apikey: serviceKey!,
    Authorization: "Bearer " + serviceKey,
  };
  const lookup = new URL("/rest/v1/profils", projectUrl);
  lookup.searchParams.set("select", "id");
  lookup.searchParams.set("identifiant", "ilike." + identifier.replaceAll("_", "\\_"));
  lookup.searchParams.set("limit", "1");

  const profiles = await fetch(lookup, { headers: adminHeaders });
  if (!profiles.ok) throw new Error("Profile lookup failed");
  const [profile] = await profiles.json();

  // An unknown name follows the same authentication path as a known name.
  const user = await fetch(projectUrl + "/auth/v1/admin/users/" + (profile?.id ?? noUserId), {
    headers: adminHeaders,
  });
  if (user.status === 404) return undefined;
  if (!user.ok) throw new Error("User lookup failed");
  const account = await user.json();
  return profile && typeof account.email === "string" ? account.email : undefined;
}

Deno.serve(async (request: Request): Promise<Response> => {
  const origin = request.headers.get("Origin") ?? "";
  const headers = new Headers({ "Cache-Control": "no-store", Vary: "Origin" });
  if (!originAllowed(origin)) {
    return Response.json({ error_code: "login_unavailable" }, { status: 403, headers });
  }

  headers.set("Access-Control-Allow-Origin", origin);
  headers.set("Access-Control-Allow-Headers", "apikey, content-type");
  headers.set("Access-Control-Allow-Methods", "POST, OPTIONS");
  const reply = (status: number, error_code: string) =>
    Response.json({ error_code }, { status, headers });

  if (request.method === "OPTIONS") return new Response(null, { status: 204, headers });
  if (request.method !== "POST") return reply(405, "invalid_credentials");
  if (!projectUrl || !serviceKey || !anonKey) return reply(503, "login_unavailable");
  if (Number(request.headers.get("Content-Length")) > 8192) {
    return reply(413, "invalid_credentials");
  }

  let body: Record<string, unknown> | null;
  try {
    body = JSON.parse(await request.text());
  } catch {
    return reply(400, "invalid_credentials");
  }
  const identifier = typeof body?.identifiant === "string" ? body.identifiant.trim() : "";
  const password = body?.password;
  const captcha = body?.captcha_token;
  if (!/^[A-Za-z0-9_.-]{3,30}$/.test(identifier) ||
      typeof password !== "string" || password.length === 0 || password.length > 288) {
    return reply(400, "invalid_credentials");
  }
  if (typeof captcha !== "string" || captcha.length === 0 || captcha.length > 2048) {
    return reply(400, "captcha_failed");
  }

  try {
    const email = await findEmail(identifier);
    const auth = await fetch(projectUrl + "/auth/v1/token?grant_type=password", {
      method: "POST",
      headers: { apikey: anonKey, "Content-Type": "application/json" },
      body: JSON.stringify({
        email: email ?? (crypto.randomUUID() + "@example.invalid"),
        password,
        gotrue_meta_security: { captcha_token: captcha },
      }),
    });
    if (auth.status === 429) return reply(429, "over_request_rate_limit");
    if (auth.status >= 500) return reply(503, "login_unavailable");

    const result = await auth.json();
    if (!auth.ok) {
      if (result.error_code === "captcha_failed") return reply(400, "captcha_failed");
      if (email && result.error_code === "email_not_confirmed") {
        return reply(400, "email_not_confirmed");
      }
      return reply(400, "invalid_credentials");
    }
    if (!email || typeof result.access_token !== "string") {
      return reply(400, "invalid_credentials");
    }

    return Response.json({
      access_token: result.access_token,
      refresh_token: result.refresh_token,
      expires_in: result.expires_in,
      user: {
        email: result.user?.email,
        user_metadata: { identifiant: result.user?.user_metadata?.identifiant ?? identifier },
      },
    }, { headers });
  } catch {
    return reply(503, "login_unavailable");
  }
});
