-- Метадані БД SportClubKR для побудови та звірки ER-діаграми
USE SportClubKR;
GO
SELECT t.name AS TableName, c.name AS ColumnName, c.column_id AS Ord,
       UPPER(ty.name) + CASE WHEN ty.name IN ('nvarchar','nchar') THEN '(' + CAST(c.max_length/2 AS VARCHAR) + ')'
                             WHEN ty.name IN ('varchar','char') THEN '(' + CAST(c.max_length AS VARCHAR) + ')'
                             WHEN ty.name = 'decimal' THEN '(' + CAST(c.precision AS VARCHAR) + ',' + CAST(c.scale AS VARCHAR) + ')'
                             WHEN ty.name = 'datetime2' THEN '(' + CAST(c.scale AS VARCHAR) + ')' ELSE '' END AS TypeName,
       c.is_nullable AS IsNullable,
       CASE WHEN EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.indexes i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                         WHERE i.is_primary_key = 1 AND ic.object_id = c.object_id AND ic.column_id = c.column_id) THEN 1 ELSE 0 END AS IsPK,
       CASE WHEN EXISTS (SELECT 1 FROM sys.foreign_key_columns fk WHERE fk.parent_object_id = c.object_id AND fk.parent_column_id = c.column_id) THEN 1 ELSE 0 END AS IsFK,
       CASE WHEN EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.indexes i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                         WHERE i.is_unique = 1 AND i.is_primary_key = 0 AND ic.object_id = c.object_id AND ic.column_id = c.column_id
                           AND (SELECT COUNT(*) FROM sys.index_columns x WHERE x.object_id = i.object_id AND x.index_id = i.index_id) = 1) THEN 1 ELSE 0 END AS IsUQ
FROM sys.tables t
JOIN sys.columns c ON c.object_id = t.object_id
JOIN sys.types ty ON ty.user_type_id = c.user_type_id
ORDER BY t.name, c.column_id;
GO
SELECT fk.name AS FkName, OBJECT_NAME(fk.parent_object_id) AS ManyTable, COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS FkColumn,
       OBJECT_NAME(fk.referenced_object_id) AS OneTable, fk.delete_referential_action_desc AS OnDelete,
       c.is_nullable AS IsNullable
FROM sys.foreign_keys fk
JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
ORDER BY ManyTable, FkName;
GO
