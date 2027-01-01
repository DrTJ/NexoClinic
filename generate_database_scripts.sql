SELECT 
    'CREATE TABLE [' + s.name + '].[' + t.name + '] (' + CHAR(13) +
    STUFF((
        SELECT ', ' + CHAR(13) + '  [' + c.name + '] ' + 
               UPPER(tp.name) + 
               CASE WHEN tp.name IN ('varchar', 'nvarchar', 'char', 'nchar') THEN '(' + CASE WHEN c.max_length = -1 THEN 'MAX' ELSE CAST(c.max_length AS VARCHAR) END + ')' 
                    WHEN tp.name IN ('decimal', 'numeric') THEN '(' + CAST(c.precision AS VARCHAR) + ',' + CAST(c.scale AS VARCHAR) + ')'
                    WHEN tp.name IN ('float', 'real') THEN '(' + CAST(c.precision AS VARCHAR) + ')'
                    ELSE '' END +
               CASE WHEN c.is_nullable = 0 THEN ' NOT NULL' ELSE ' NULL' END +
               CASE WHEN dc.definition IS NOT NULL THEN ' DEFAULT ' + dc.definition ELSE '' END +
               CASE WHEN ic.is_primary_key = 1 THEN ' PRIMARY KEY' ELSE '' END
        FROM sys.columns c
        INNER JOIN sys.types tp ON c.user_type_id = tp.user_type_id
        LEFT JOIN sys.default_constraints dc ON c.default_object_id = dc.object_id
        LEFT JOIN (
            SELECT ic.object_id, ic.column_id, 1 as is_primary_key
            FROM sys.index_columns ic
            INNER JOIN sys.indexes i ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            WHERE i.is_primary_key = 1
        ) ic ON c.object_id = ic.object_id AND c.column_id = ic.column_id
        WHERE c.object_id = t.object_id
        FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, '') + CHAR(13) + ');' + CHAR(13) + CHAR(13)
    AS [Create Script]
FROM sys.tables t
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
-- ORDER BY s.name, t.name

UNION ALL

SELECT 
    'CREATE VIEW [' + s.name + '].[' + v.name + '] AS' + CHAR(13) +
    m.definition + CHAR(13) + CHAR(13)
    AS [Create Script]
FROM sys.views v
INNER JOIN sys.schemas s ON v.schema_id = s.schema_id
INNER JOIN sys.sql_modules m ON v.object_id = m.object_id
-- ORDER BY s.name, v.name

UNION ALL

SELECT 
    'CREATE PROCEDURE [' + s.name + '].[' + p.name + '] ' +
    STUFF((
        SELECT ', @' + pr.name + ' ' + 
               CASE WHEN pr.is_output = 1 THEN 'OUTPUT ' ELSE '' END +
               UPPER(tp.name) + 
               CASE WHEN tp.name IN ('varchar', 'nvarchar', 'char', 'nchar') THEN '(' + CASE WHEN pr.max_length = -1 THEN 'MAX' ELSE CAST(pr.max_length AS VARCHAR) END + ')' 
                    WHEN tp.name IN ('decimal', 'numeric') THEN '(' + CAST(pr.precision AS VARCHAR) + ',' + CAST(pr.scale AS VARCHAR) + ')'
                    WHEN tp.name IN ('float', 'real') THEN '(' + CAST(pr.precision AS VARCHAR) + ')'
                    ELSE '' END
        FROM sys.parameters pr
        INNER JOIN sys.types tp ON pr.user_type_id = tp.user_type_id
        WHERE pr.object_id = p.object_id AND pr.parameter_id > 0
        ORDER BY pr.parameter_id
        FOR XML PATH('')
    ), 1, 1, '(') + 
    CASE WHEN (
        SELECT COUNT(*) 
        FROM sys.parameters pr 
        WHERE pr.object_id = p.object_id AND pr.parameter_id > 0
    ) > 0 THEN ')' ELSE '' END + CHAR(13) + 'AS' + CHAR(13) +
    m.definition + CHAR(13) + CHAR(13)
    AS [Create Script]
FROM sys.procedures p
INNER JOIN sys.schemas s ON p.schema_id = s.schema_id
INNER JOIN sys.sql_modules m ON p.object_id = m.object_id
-- ORDER BY s.name, p.name

UNION ALL

SELECT 
    CASE 
        WHEN f.type = 'FN' THEN 'CREATE FUNCTION [' + s.name + '].[' + f.name + '] '
        WHEN f.type = 'IF' THEN 'CREATE FUNCTION [' + s.name + '].[' + f.name + '] '
        WHEN f.type = 'TF' THEN 'CREATE FUNCTION [' + s.name + '].[' + f.name + '] '
    END +
    STUFF((
        SELECT ', @' + pr.name + ' ' + 
               UPPER(tp.name) + 
               CASE WHEN tp.name IN ('varchar', 'nvarchar', 'char', 'nchar') THEN '(' + CASE WHEN pr.max_length = -1 THEN 'MAX' ELSE CAST(pr.max_length AS VARCHAR) END + ')' 
                    WHEN tp.name IN ('decimal', 'numeric') THEN '(' + CAST(pr.precision AS VARCHAR) + ',' + CAST(pr.scale AS VARCHAR) + ')'
                    WHEN tp.name IN ('float', 'real') THEN '(' + CAST(pr.precision AS VARCHAR) + ')'
                    ELSE '' END
        FROM sys.parameters pr
        INNER JOIN sys.types tp ON pr.user_type_id = tp.user_type_id
        WHERE pr.object_id = f.object_id AND pr.parameter_id > 0
        ORDER BY pr.parameter_id
        FOR XML PATH('')
    ), 1, 1, '(') + 
    CASE WHEN (
        SELECT COUNT(*) 
        FROM sys.parameters pr 
        WHERE pr.object_id = f.object_id AND pr.parameter_id > 0
    ) > 0 THEN ')' ELSE '' END +
    ' RETURNS ' + 
    CASE 
        WHEN f.type = 'FN' THEN 
            CASE WHEN rt.name IN ('varchar', 'nvarchar', 'char', 'nchar') THEN rt.name + '(' + CASE WHEN rt.max_length = -1 THEN 'MAX' ELSE CAST(rt.max_length AS VARCHAR) END + ')' 
                 WHEN rt.name IN ('decimal', 'numeric') THEN rt.name + '(' + CAST(rt.precision AS VARCHAR) + ',' + CAST(rt.scale AS VARCHAR) + ')'
                 WHEN rt.name IN ('float', 'real') THEN rt.name + '(' + CAST(rt.precision AS VARCHAR) + ')'
                 ELSE UPPER(rt.name) END
        WHEN f.type = 'IF' THEN 'TABLE'
        WHEN f.type = 'TF' THEN 'TABLE'
    END + CHAR(13) + 'AS' + CHAR(13) +
    'BEGIN' + CHAR(13) +
    m.definition +
    CHAR(13) + 'END' + CHAR(13) + CHAR(13)
    AS [Create Script]
FROM sys.objects f
INNER JOIN sys.schemas s ON f.schema_id = s.schema_id
INNER JOIN sys.sql_modules m ON f.object_id = m.object_id
LEFT JOIN sys.parameters rp ON f.object_id = rp.object_id AND rp.parameter_id = 0
LEFT JOIN sys.types rt ON rp.user_type_id = rt.user_type_id
WHERE f.type IN ('FN', 'IF', 'TF')
-- ORDER BY s.name, f.name;
