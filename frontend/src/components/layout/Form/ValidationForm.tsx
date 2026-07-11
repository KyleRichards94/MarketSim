import {useRef} from "react";

export function ValidationForm(props :
                               {
                                   onSubmit: (e:React.FormEvent<HTMLFormElement>) => void;
                                   children: React.ReactNode;
                                   className:string;
                               }){

    const formRef = useRef<HTMLFormElement>(null)

    function HandleSubmit(e: React.FormEvent<HTMLFormElement>){
        e.preventDefault();
        formRef.current?.classList.add("was-validated");
        if(props.onSubmit != null){
            props.onSubmit(e);
        }
    }

    return (
        <>
            <form ref={formRef} className={props.className} onSubmit={(e) => HandleSubmit(e)} noValidate>
                {props.children}
            </form>
        </>
    )
}
