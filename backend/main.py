from fastapi import FastAPI, Depends, HTTPException, status
from fastapi.security import OAuth2PasswordBearer, OAuth2PasswordRequestForm
from sqlalchemy.orm import Session
from pydantic import BaseModel
from typing import List, Optional
from datetime import datetime
import models
import database
import auth_simple as auth
from fastapi.middleware.cors import CORSMiddleware


# Создание таблиц
models.Base.metadata.create_all(bind=database.engine)

app = FastAPI(title="ФинУчет API")

# Разрешаем CORS для WPF приложения
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

oauth2_scheme = OAuth2PasswordBearer(tokenUrl="token")

# --- Схемы ---
class UserCreate(BaseModel):
    username: str
    password: str

class TransactionCreate(BaseModel):
    amount: float
    description: str
    type: str
    category_id: int
    date: Optional[datetime] = None

class TransactionResponse(TransactionCreate):
    id: int
    
    class Config:
        from_attributes = True

# --- Зависимости ---
def get_current_user(token: str = Depends(oauth2_scheme), db: Session = Depends(database.get_db)):
    credentials_exception = HTTPException(status_code=401, detail="Invalid credentials")
    try:
        payload = auth.jwt.decode(token, auth.SECRET_KEY, algorithms=[auth.ALGORITHM])
        username: str = payload.get("sub")
        if username is None:
            raise credentials_exception
    except auth.JWTError:
        raise credentials_exception
    user = db.query(models.User).filter(models.User.username == username).first()
    if user is None:
        raise credentials_exception
    return user

# --- Эндпоинты ---
@app.post("/register")
def register(user: UserCreate, db: Session = Depends(database.get_db)):
    # Проверяем, существует ли пользователь
    db_user = db.query(models.User).filter(models.User.username == user.username).first()
    if db_user:
        raise HTTPException(status_code=400, detail="Username already registered")
    
    # Создаем нового пользователя
    hashed_pw = auth.get_password_hash(user.password)
    db_user = models.User(username=user.username, hashed_password=hashed_pw)
    db.add(db_user)
    db.commit()
    db.refresh(db_user)
    
    return {"msg": "User created"}

@app.post("/token")
def login(form_data: OAuth2PasswordRequestForm = Depends(), db: Session = Depends(database.get_db)):
    user = db.query(models.User).filter(models.User.username == form_data.username).first()
    if not user or not auth.verify_password(form_data.password, user.hashed_password):
        raise HTTPException(status_code=401, detail="Incorrect username or password")
    access_token = auth.create_access_token(data={"sub": user.username})
    return {"access_token": access_token, "token_type": "bearer"}

@app.get("/transactions", response_model=List[TransactionResponse])
def get_transactions(db: Session = Depends(database.get_db), current_user: models.User = Depends(get_current_user)):
    return db.query(models.Transaction).filter(models.Transaction.user_id == current_user.id).all()

@app.post("/transactions")
def create_transaction(tr: TransactionCreate, db: Session = Depends(database.get_db), current_user: models.User = Depends(get_current_user)):
    # Получаем данные из запроса
    data = tr.model_dump()
    # Устанавливаем user_id
    data['user_id'] = current_user.id
    # Устанавливаем дату, если не передана
    if 'date' not in data or data['date'] is None:
        data['date'] = datetime.utcnow()
    
    db_tr = models.Transaction(**data)
    db.add(db_tr)
    db.commit()
    db.refresh(db_tr)
    return db_tr

@app.delete("/transactions/{tr_id}")
def delete_transaction(tr_id: int, db: Session = Depends(database.get_db), current_user: models.User = Depends(get_current_user)):
    tr = db.query(models.Transaction).filter(models.Transaction.id == tr_id, models.Transaction.user_id == current_user.id).first()
    if not tr:
        raise HTTPException(status_code=404, detail="Not found")
    db.delete(tr)
    db.commit()
    return {"msg": "Deleted"}

@app.get("/categories")
def get_categories(db: Session = Depends(database.get_db), current_user: models.User = Depends(get_current_user)):
    return db.query(models.Category).filter(models.Category.user_id == current_user.id).all()
# --- Модель для категории ---
class CategoryCreate(BaseModel):
    name: str
    type: str  # 'income' or 'expense'

class CategoryResponse(CategoryCreate):
    id: int
    user_id: int
    
    class Config:
        from_attributes = True

# --- Эндпоинты для категорий ---

# Получить все категории пользователя
@app.get("/categories", response_model=List[CategoryResponse])
def get_categories(db: Session = Depends(database.get_db), current_user: models.User = Depends(get_current_user)):
    return db.query(models.Category).filter(models.Category.user_id == current_user.id).all()

# Создать категорию
@app.post("/categories", response_model=CategoryResponse)
def create_category(category: CategoryCreate, db: Session = Depends(database.get_db), current_user: models.User = Depends(get_current_user)):
    db_category = models.Category(
        name=category.name,
        type=category.type,
        user_id=current_user.id
    )
    db.add(db_category)
    db.commit()
    db.refresh(db_category)
    return db_category

# Обновить категорию
@app.put("/categories/{category_id}", response_model=CategoryResponse)
def update_category(category_id: int, category: CategoryCreate, db: Session = Depends(database.get_db), current_user: models.User = Depends(get_current_user)):
    db_category = db.query(models.Category).filter(
        models.Category.id == category_id,
        models.Category.user_id == current_user.id
    ).first()
    if not db_category:
        raise HTTPException(status_code=404, detail="Category not found")
    
    db_category.name = category.name
    db_category.type = category.type
    db.commit()
    db.refresh(db_category)
    return db_category

# Удалить категорию
@app.delete("/categories/{category_id}")
def delete_category(category_id: int, db: Session = Depends(database.get_db), current_user: models.User = Depends(get_current_user)):
    db_category = db.query(models.Category).filter(
        models.Category.id == category_id,
        models.Category.user_id == current_user.id
    ).first()
    if not db_category:
        raise HTTPException(status_code=404, detail="Category not found")
    
    # Проверяем, есть ли транзакции с этой категорией
    transactions = db.query(models.Transaction).filter(models.Transaction.category_id == category_id).first()
    if transactions:
        raise HTTPException(status_code=400, detail="Cannot delete category with existing transactions")
    
    db.delete(db_category)
    db.commit()
    return {"msg": "Category deleted"}