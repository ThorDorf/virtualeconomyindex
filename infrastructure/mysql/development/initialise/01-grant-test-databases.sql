-- Runs once, when the data volume is created. The image has already created the database and user virtualeconomyindex.
-- The user may also create and use databases named virtualeconomyindex_<anything>, for example for tests.
GRANT ALL PRIVILEGES ON `virtualeconomyindex\_%`.* TO 'virtualeconomyindex'@'%';
