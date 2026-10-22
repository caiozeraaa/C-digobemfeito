export interface LoginRequest {
    email: string;
    senha: string;
}

export interface LoginResponse {
    token: string;
    nome: string;
    email: string;
}

export type AuthUser = LoginResponse;