-- Portal Config — seed both brands currently in production.
--
-- Exported from the Hono stub API's Postgres DB on 2026-06-22. Re-run-safe via
-- INSERT … ON DUPLICATE KEY UPDATE so applying this twice keeps the data in
-- the file authoritative.

USE portal_config;

INSERT INTO funding_entities (
    id, slug, name, primary_hostname, alt_hostnames, theme, support_email, support_phone
) VALUES
(
    'aec7e3ac-2ae0-424d-a98b-5b9a597b9147',
    'redwood',
    'Redwood Business Loans',
    'login.redwoodloans.com',
    JSON_ARRAY('redwood.localhost'),
    JSON_OBJECT(
        'blue', '#b82218',
        'navy', '#5c130c',
        'text', '#1f1310',
        'accent', '255 227 227',
        'blueMid', '#d62f23',
        'logoUrl', '/brand/redwood-logo.svg',
        'logoUrlOnDark', '/brand/redwood-logo-on-dark.svg',
        'faviconUrl', '/brand/favicon-redwood.svg',
        'primary', '184 34 24',
        'surface', '#ffffff',
        'navyDeep', '#2e0906',
        'blueFaint', '#fdecea',
        'blueLight', '#f0b3ad',
        'primaryFg', '255 255 255',
        'textFaint', '#a98882',
        'textMuted', '#6e4a44',
        'loginStats', JSON_ARRAY(
            JSON_OBJECT('label', 'Funding', 'value', 'Up to $1M'),
            JSON_OBJECT('label', 'As fast as', 'value', '2 days'),
            JSON_OBJECT('label', 'Account access', 'value', '24/7')
        ),
        'logoOnDark', true,
        'borderColor', 'rgba(139,26,18,0.18)',
        'surfaceSoft', '#fbf5f4',
        'loginEyebrow', 'Merchant Portal',
        'loginTagline', 'Sign in to track your funding, review your ledger, and manage your account.',
        'statusOpenBg', '#e6f7f1',
        'statusOpenFg', '#0d7a52',
        'loginHeadline', 'Fueling _ambition_.',
        'statusClosedBg', '#f4eceb',
        'statusClosedFg', '#6e4a44',
        'borderColorStrong', 'rgba(139,26,18,0.32)',
        'statusCollectionsBg', '#fdecea',
        'statusCollectionsFg', '#b52a1e'
    ),
    NULL,
    '(801) 515-5626'
),
(
    '340a67ce-b063-4712-93ea-66733b9ce3dc',
    'fox',
    'Fox Business Funding',
    'fox.fundingplatform.co',
    JSON_ARRAY('localhost', '127.0.0.1'),
    JSON_OBJECT(
        'blue', '#1e55b7',
        'navy', '#0b1f3d',
        'text', '#0a1830',
        'accent', '30 85 183',
        'blueMid', '#2a6fda',
        'logoUrl', '/brand/fox-logo.svg',
        'faviconUrl', '/brand/favicon-fox.svg',
        'primary', '11 31 61',
        'surface', '#ffffff',
        'navyDeep', '#061328',
        'blueFaint', '#eef3fa',
        'blueLight', '#c5d6f0',
        'primaryFg', '255 255 255',
        'textFaint', '#8c9fbb',
        'textMuted', '#4a5e7a',
        'loginStats', JSON_ARRAY(
            JSON_OBJECT('label', 'Funded', 'value', '$2.4B+'),
            JSON_OBJECT('label', 'Merchants', 'value', '18,000+'),
            JSON_OBJECT('label', 'Avg. Funding', 'value', '24h')
        ),
        'logoOnDark', true,
        'borderColor', 'rgba(11,31,61,0.18)',
        'surfaceSoft', '#f4f7fb',
        'loginEyebrow', 'Merchant Portal',
        'loginTagline', 'Sign in to track your advance, review your ledger, and manage your account.',
        'statusOpenBg', '#e6f7f1',
        'statusOpenFg', '#0d7a52',
        'loginHeadline', 'Capital, _refined_.',
        'statusClosedBg', '#eef3fa',
        'statusClosedFg', '#4a5e7a',
        'borderColorStrong', 'rgba(11,31,61,0.30)',
        'statusCollectionsBg', '#fdecea',
        'statusCollectionsFg', '#b52a1e'
    ),
    NULL,
    NULL
)
ON DUPLICATE KEY UPDATE
    name             = VALUES(name),
    primary_hostname = VALUES(primary_hostname),
    alt_hostnames    = VALUES(alt_hostnames),
    theme            = VALUES(theme),
    support_email    = VALUES(support_email),
    support_phone    = VALUES(support_phone);
