import "./LoginPage.css"
import {Button} from 'react-bootstrap'
import {useState} from "react";
import {ValidationForm} from "@/components/layout/Form/ValidationForm.tsx";
import {InvalidFeedback} from "@/components/layout/Form/InvalidFeedback.tsx";
import {Login} from "@/lib/api/Auth/MarketLabAuthentication.ts";
import type {LoginRequest} from "@/types/Login/LoginRequest.ts";
import type {ApiResult} from "@/lib/api/MarketSimApiAccess.ts";
import type {LoginResponse} from "@/types/Login/LoginResponse.ts";
import type {ErrorResponse} from "@/lib/api/MarketSimApiAccess.ts";

// Login page (route: "/login"). Intentionally empty — form comes later.
export function LoginPage() {
    const [email, setEmail] = useState('');
    const [password, setPassword] = useState('');

    const [error, setError] = useState<ErrorResponse>();

    async function HandleSubmit(e: React.FormEvent<HTMLFormElement>){
        e.preventDefault();
        const credentials : LoginRequest = {
           userNameOrEmail: email,
            password: password,
        };

        const response:ApiResult<LoginResponse> = await Login(credentials);

        if(!response.ok){
            console.log(response.error);
            setError(response.error);
        }
    }

  return (
    <main >
        <ValidationForm className="w-100 d-flex align-content-center justify-content-center w-100 p-5"
              onSubmit={(e) => HandleSubmit(e)}>
                <div className="login-form p-5 text-light gap-1">

                    <h1 className="form-label text-center">Market Sim</h1>

                    <hr/>
                    <section>
                        <label className="form-label" htmlFor="email">Email or Username:</label>
                        <input value={email} onChange={e => setEmail(e.target.value)} className="form-control" type="text" placeholder="Email or Username.." required />
                        <InvalidFeedback>
                            Please provide a valid email address or username.
                        </InvalidFeedback>
                    </section>

                    <section>
                        <label className="form-label" htmlFor="email">Password:</label>
                        <input value={password}  onChange={e => setPassword(e.target.value)}  className="form-control" type="text" placeholder="Password.." required />
                        <InvalidFeedback>
                            You must provide your password.
                        </InvalidFeedback>
                    </section>
                    <p className="text-center text-danger">
                       {error ? error.detail : null }
                    </p>

                    <hr/>
                    <Button type="submit" className="w-100">Login</Button>

                    <div className="flex-row-reverse justify-content-center align-items-center gap-2">
                        <a href="/wip">Create Account </a>
                    </div>
                </div>
        </ValidationForm>
    </main>
  )
}