-- Initial admin seed.
-- Default credentials:
--   email: admin@supermarket.local
--   login: admin
--   password: StrongPass1
-- Roles:
--   0 = Guest
--   1 = User
--   2 = Manager
--   3 = Administrator

INSERT INTO users (
    created_at_utc,
    full_name,
    email,
    login,
    password_hash,
    role,
    phone
)
VALUES (
    timezone('utc', now()),
    'Администратор',
    'admin@supermarket.local',
    'admin',
    '100000.QTFiMkMzZDRFNWY2RzdoOA==.kFH24lSp0AY75BTmt30XD6Imbq++MG9zOm6oJpGmYkE=',
    3,
    NULL
)
ON CONFLICT (email) DO UPDATE
SET
    full_name = EXCLUDED.full_name,
    login = EXCLUDED.login,
    password_hash = EXCLUDED.password_hash,
    role = EXCLUDED.role,
    phone = EXCLUDED.phone;
