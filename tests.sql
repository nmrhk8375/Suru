BEGIN;
DO $$
DECLARE a int; b int; cow int; liters numeric;
BEGIN
 INSERT INTO suru.accounts(email,salt,digest) VALUES('test1@example.invalid','a','a') RETURNING id INTO a;
 INSERT INTO suru.accounts(email,salt,digest) VALUES('test2@example.invalid','b','b') RETURNING id INTO b;
 INSERT INTO suru.animals VALUES(DEFAULT,a,'TR42','Mavi','Holstein','Dişi','2022-01-01',500,'A','Sağlıklı') RETURNING id INTO cow;
 INSERT INTO suru.milk VALUES(DEFAULT,a,cow,current_date,10,5,8,'A',4,'');
 SELECT sum(morning+noon+evening) INTO liters FROM suru.milk WHERE owner=a AND day=current_date;
 ASSERT liters=23;
 BEGIN
  INSERT INTO suru.milk VALUES(DEFAULT,a,cow,current_date,1,2,3,'A',4,'');
  RAISE EXCEPTION 'Duplicate accepted';
 EXCEPTION WHEN unique_violation THEN NULL; END;
 BEGIN
  INSERT INTO suru.milk VALUES(DEFAULT,b,cow,current_date,1,2,3,'A',4,'');
  RAISE EXCEPTION 'Other owner accepted';
 EXCEPTION WHEN foreign_key_violation THEN NULL; END;
 INSERT INTO suru.health VALUES(DEFAULT,a,cow,current_date,'Kontrol','Kontrol','',38,'',current_date+2,false);
 ASSERT (SELECT count(*) FROM suru.health WHERE owner=a AND NOT done AND due<=current_date+7)=1;
 BEGIN
  DELETE FROM suru.animals WHERE id=cow;
  RAISE EXCEPTION 'Lost history';
 EXCEPTION WHEN foreign_key_violation THEN NULL; END;
 INSERT INTO suru.finance VALUES(DEFAULT,a,current_date,'Gelir','Süt',23,10.50,'','Nakit');
 ASSERT (SELECT sum(round(price*amount,2)) FROM suru.finance WHERE owner=a)=241.50;
END $$;
ROLLBACK;
