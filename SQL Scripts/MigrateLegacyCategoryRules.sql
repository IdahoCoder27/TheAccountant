SET XACT_ABORT ON;

DECLARE @UserId NVARCHAR(450) = (SELECT Id FROM AspNetUsers WHERE UserName = 'Allen');
DECLARE @BasePriority INT;

BEGIN TRANSACTION;

IF NOT EXISTS (
    SELECT 1
    FROM AspNetUsers
    WHERE Id = @UserId
)
    THROW 50001, 'Invalid user ID.', 1;

SELECT @BasePriority = ISNULL(MAX(Priority), 99)
FROM CategoryRules
WHERE UserId = @UserId;

IF @BasePriority > 9981
    THROW 50002, 'Insufficient priority range.', 1;

INSERT INTO CategoryRules
(
    UserId,
    Pattern,
    Category,
    Priority,
    IsActive,
    CreatedUtc
)
SELECT
    @UserId,
    patterns.value,
    defaults.Category,
    @BasePriority + defaults.RuleOrder,
    1,
    SYSUTCDATETIME()
FROM
(
    VALUES
    (1, 'Fuel',
        'FRED M FUEL'),

    (2, 'Dining',
        'MCDONALD|LA CREME FROZEN|PANDA EXPRESS|DUTCH BROS|CAFE RIO|DAVES HOT CHICKEN|MILONGUITAS'),

    (3, 'Personal Care',
        'COSTCUTTERS'),

    (4, 'Groceries',
        'ALBERTSON|BILLA DANKT'),

    (5, 'Shopping',
        'NORDSTROM RACK|MACY''S|ROSS STORES|DSW|PASST SCHUHE'),

    (6, 'Entertainment',
        'PRIME VIDEO'),

    (7, 'Healthcare',
        'EMPATICA'),

    (8, 'Groceries',
        'ALBERTSONS|WINCO|COSTCO|FRED-MEYER|FRED MEYER|M & W MARKETS|OLD FASHIONED FRUIT'),

    (9, 'Dining',
        'DOORDASH|JERSEY MIKES|POPEYES|JAMBA|AUNTIE ANNES|PERCY|REED''S DAIRY'),

    (10, 'Fuel',
        'CHEVRON|STINKER|JACKSONS FOOD'),

    (11, 'Subscriptions',
        'NETFLIX|DISNEY PLUS|PARAMOUNT+|PEACOCK|PLAYSTATION|BLIZZARD|AUDIBLE|UBER *ONE|EPIX'),

    (12, 'Phone',
        'ATT*BILL|ATT*PAYMENT|AT&T|VERIZON|T-MOBILE'),

    (13, 'Internet',
        'SPARKLIGHT|CENTURYLINK|QUANTUM FIBER|TDS'),

    (14, 'Utilities',
        'MICROSOFT'),

    (15, 'Insurance',
        'FARM BUREAU'),

    (16, 'Healthcare',
        'ST LUKES|TRINITY HEALTH|WALGREENS'),

    (17, 'Shopping',
        'AMAZON|WAL-MART|WALMART|DOLLAR TREE|AUTOZONE'),

    (18, 'Travel',
        'AGODA|HOTEL|AIRBNB'),

    (19, 'Personal Care',
        'GREAT CLIPS|BROW 4 U')

) AS defaults (RuleOrder, Category, Patterns)

CROSS APPLY STRING_SPLIT(
    defaults.Patterns, '|'
) AS patterns

WHERE NOT EXISTS
(
    SELECT 1
    FROM CategoryRules AS existing
    WHERE existing.UserId = @UserId
      AND UPPER(LTRIM(RTRIM(existing.Pattern)))
          = patterns.value
);

SELECT @@ROWCOUNT AS RulesInserted;

COMMIT TRANSACTION;