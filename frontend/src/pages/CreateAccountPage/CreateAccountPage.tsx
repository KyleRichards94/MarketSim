import {ValidationForm} from "@/components/layout/Form/ValidationForm.tsx";
import {useState} from "react";
import {InvalidFeedback} from "@/components/layout/Form/InvalidFeedback.tsx";
import {Button} from "react-bootstrap";
import type {CreateUserRequest} from "@/types/Users/CreateUserRequest.ts";
import type {ApiResult, ErrorResponse} from "@/lib/api/MarketSimApiAccess.ts";
import {CreateUser} from "@/lib/api/Users/CreateUser.ts";
import type {CreateUsersResponse} from "@/types/Users/CreateUsersResponse.ts";
import {useNavigate} from "react-router-dom";

export function CreateAccountPage(){
    const navigate = useNavigate();
    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");
    const [confirmPassword, setConfirmPassword] = useState("");
    const [username, setUsername] = useState("");
    const [passwordDoesNotMatch, setpasswordDoesNotMatch] = useState(false);

    const [error, setError] = useState<ErrorResponse>();

    async function HandleSubmit(e: React.FormEvent<HTMLFormElement>){
        e.preventDefault();

        if(password != confirmPassword){
            setpasswordDoesNotMatch(true);
            return;
        } else {
            setpasswordDoesNotMatch(false);
        }

        const data:CreateUserRequest = {
            UserName: username,
            Email: email,
            Password: password,
        }

        const response:ApiResult<CreateUsersResponse> = await CreateUser(data);

        if(!response.ok)
        {
            setError(response.error);
        } else {
            navigate("/"); // probably not the best UX..
        }
    }

    return (
        <>
            <ValidationForm className="w-100 d-flex align-content-center justify-content-center w-100 p-5"
                            onSubmit={e => HandleSubmit(e)}>

                <div className="form-card p-5 text-light gap-1">

                    <h1 className="form-label text-center">Create Account</h1>

                    <section>
                        <label className="form-label">User Name:</label>
                        <input value={username}
                               onChange={e => setUsername(e.target.value)}
                               className="form-control"
                               id="email"
                               name="email"
                               required />
                        <InvalidFeedback>
                            Please provide a username.
                        </InvalidFeedback>
                        {error ? <ListErrors errors={error.errors}
                                             filter={e => e.includes("UserName")} />: null }
                    </section>

                    <section>
                        <label className="form-label">Email:</label>
                        <input value={email} onChange={e => setEmail(e.target.value)}
                               type="email"
                               className="form-control"
                               id="email"
                               name="email"
                               required />
                        <InvalidFeedback>
                            Please provide a valid email address.
                        </InvalidFeedback>
                        {error ? <ListErrors errors={error.errors}
                                            filter={e => e.includes("Email")} />
                                : null }
                    </section>

                    <section>
                        <label className="form-label">Password:</label>
                        <input value={password}
                               onChange={e => setPassword(e.target.value)}
                               type="password"
                               className="form-control"
                               id="email"
                               name="email"
                               required />
                        <InvalidFeedback>
                            Please provide a valid password.
                        </InvalidFeedback>
                    </section>

                    <section>
                        <label className="form-label">Confirm Password:</label>
                        <input value={confirmPassword}
                               onChange={e => setConfirmPassword(e.target.value)}
                               type="password"
                               className="form-control "
                               id="email"
                               name="password"
                               required />

                        {error ? <ListErrors errors={error.errors}
                                             filter={e => e.includes("Password")} />
                         : null }

                    </section>

                    {passwordDoesNotMatch ?
                        <p className={"alert alert-danger"}>
                            Passwords must match.
                        </p>
                        : null}
                    <hr />

                    <Button type="submit" className="w-100">Create</Button>

                </div>
            </ValidationForm>
        </>
    )
}

export function ListErrors(props : {errors: string[], filter:(item:string) => boolean})
{
    return (
        props.errors.filter(props.filter).map(e => (
            <li className={"small form-label text-danger"}>
                {e}
            </li>))
    );
}